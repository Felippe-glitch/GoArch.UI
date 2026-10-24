# `Jobs` layer — Background work

> Work that must not run inside an HTTP request: slow, retryable, or triggered by time. Each job is
> a `BackgroundService` registered by the IoC (`AddJobs`). References `App` (ports such as
> `IEmailSender`) and `Infra` (the `DbContext` and its persistence-only tables).

## Responsibility

- Pick up work that request handlers left behind (today: the e-mail outbox) and carry it out.
- Retry with backoff, record the outcome, and never let one failure stop the host.

## What lives here

```
Jobs/
├─ Emails/EmailDispatcherJob.cs   # delivers the email_outbox table
└─ Auth/AuthCleanupJob.cs         # deletes expired sessions and device trusts
```

## Where jobs run

Inside the **API process**: `AddJobs` registers them as hosted services, so they start with
`app.Run()` (after migrations) and stop with it. One deployable, nothing extra to run locally.

The jobs are written to tolerate several copies running at once (several API instances), so they can
later move to a dedicated worker process without changes: that host would only call `AddJobs`.

## `AuthCleanupJob`

Once at startup and then hourly, deletes the `user_sessions` and `trusted_devices` rows whose
`expires_at` has passed. Their cookies expired at the same instant, so nothing can present them
anymore; without this every login and refresh would add rows forever. Two instances deleting at
once is harmless.

## `EmailDispatcherJob`

Every 5 seconds, inside one transaction:

1. Locks up to 10 due e-mails with `SELECT … FOR UPDATE SKIP LOCKED`. Rows another instance already
   holds are skipped, not waited on, so no e-mail is sent twice by concurrent dispatchers.
2. Sends each one through `IEmailSender`.
3. Records the outcome: sent (bodies cleared, they may carry single-use links), or failed and
   rescheduled with exponential backoff (1, 4, 16, 64 min). After 5 attempts it gives up (`failed_at`).
4. Commits, releasing the locks. A full batch means more may be due, so it loops before waiting.

Delivery is **at-least-once**: if the process dies after sending but before committing, that batch is
sent again on the next run. Recipient and body never go to the log, only the e-mail id.

Useful queries:

```sql
-- waiting / retrying
SELECT id, to_address, subject, attempts, next_attempt_at, last_error
FROM public.email_outbox WHERE sent_at IS NULL AND failed_at IS NULL ORDER BY next_attempt_at;

-- given up
SELECT id, to_address, subject, attempts, last_error, failed_at
FROM public.email_outbox WHERE failed_at IS NOT NULL ORDER BY failed_at DESC;
```

## Adding a job

1. `<Feature>/<Name>Job.cs` deriving from `BackgroundService`.
2. Resolve scoped services (`DbContext`, repositories) from a **new scope per run**
   (`IServiceScopeFactory`): the job itself is a singleton.
3. Catch exceptions inside the loop: an unhandled one in a `BackgroundService` stops the whole host,
   API included.
4. Make it safe to run on several instances at once (row locks, idempotent work).
5. Register it in `AddJobs` (IoC).
