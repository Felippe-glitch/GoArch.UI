import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '@app/core/auth/services/auth.service';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmCardImports } from '@spartan-ng/helm/card';
import { HlmInputImports } from '@spartan-ng/helm/input';
import { HlmLabelImports } from '@spartan-ng/helm/label';

@Component({
  imports: [ReactiveFormsModule, HlmButtonImports, HlmCardImports, HlmInputImports, HlmLabelImports],
  selector: 'app-login',
  styleUrl: './login.component.css',
  templateUrl: './login.component.html',
})
export class LoginComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly formBuilder = inject(NonNullableFormBuilder);

  protected readonly form = this.formBuilder.group({
    login: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected readonly loading = signal(false)
  protected readonly errorMessage = signal<string | null>(
    externalErrorMessage(this.route.snapshot.queryParamMap.get('error')),
  )

  protected externalUrl(provider: 'google' | 'github'): string {
    return `/api/auth/external/${provider}?returnUrl=${encodeURIComponent('/home')}`;
  }

  protected async submit(): Promise<void> {
    if (this.form.invalid) {
      this.form.markAllAsTouched()
      return
    }

    this.loading.set(true)
    this.errorMessage.set(null)

    try {
      await this.auth.login(this.form.getRawValue())
      await this.router.navigateByUrl('/home')
    } catch (error) {
      this.errorMessage.set(messageFor(error));
    } finally {
      this.loading.set(false)
    }
  }
}

// Codes sent by the API after an external sign-in (ExternalAuthDefaults).
function externalErrorMessage(code: string | null): string | null {
  switch (code) {
    case 'account_exists':
      return 'Já existe uma conta com este e-mail. Entre com e-mail e senha.';
    case 'external_login_failed':
      return 'Não foi possível entrar com o provedor escolhido. Tente novamente.';
    default:
      return null;
  }
}

function messageFor(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 401) return 'Usuário/e-mail ou senha inválidos.';
    if (error.status === 429) return 'Muitas tentativas. Aguarde um minuto e tente de novo.';
    if (error.status === 0) return 'Não foi possível falar com o servidor. A API está rodando?';
  }
  return 'Erro inesperado. Tente novamente.';
}
