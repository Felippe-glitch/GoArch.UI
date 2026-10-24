import { HttpClient } from "@angular/common/http";
import { computed, inject, Injectable, signal } from "@angular/core";
import { Router } from "@angular/router";
import { catchError, finalize, firstValueFrom, map, Observable, shareReplay, throwError } from "rxjs";
import { AccessTokenResponse, LoginRequest, User } from "../models/auth.model";


@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly http = inject(HttpClient);
    private readonly router = inject(Router);

    private readonly _accessToken = signal<string | null>(null);
    private readonly _user = signal<User | null>(null);

    readonly accessToken = this._accessToken.asReadonly();
    readonly user = this._user.asReadonly();

    readonly isAuthenticated = computed(() => !!this._accessToken());

    private refreshInFlight: Observable<string> | null = null;

    async login(credentials: LoginRequest): Promise<void> {
        const response = await firstValueFrom(
            this.http.post<AccessTokenResponse>('/api/auth/login', credentials)
        )
        this._accessToken.set(response.accessToken);
        await this.loadCurrentUser()
    }

    async logout(): Promise<void> {
        try {
            await firstValueFrom(this.http.post('/api/auth/logout', null));
        } finally {
            this.clearSession();
            await this.router.navigate(['/login']);
        }
    }

    refresh(): Observable<string> {
        this.refreshInFlight ??= this.http
            .post<AccessTokenResponse>('/api/auth/refresh', null)
            .pipe(
                map((response) => {
                    this._accessToken.set(response.accessToken);
                    return response.accessToken;
                }),
                catchError((error: unknown) => {
                    this.clearSession();
                    return throwError(() => error);
                }),
                finalize(() => (this.refreshInFlight = null)),
                shareReplay(1),
            );

        return this.refreshInFlight;
    }

    async restoreSession(): Promise<void> {
        try {
            await firstValueFrom(this.refresh())
            await this.loadCurrentUser();
        } catch {
            // no valid refresh cookie: stay signed out
        }
    }

    private async loadCurrentUser(): Promise<void> {
        this._user.set(await firstValueFrom(this.http.get<User>('/api/users/me')));
    }

    private clearSession(): void {
        this._accessToken.set(null);
        this._user.set(null);
    }

}