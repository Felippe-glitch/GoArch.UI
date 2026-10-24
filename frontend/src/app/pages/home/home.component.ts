import { Component, inject, signal } from '@angular/core';
import { AuthService } from '@app/core/auth/services/auth.service';
import { HlmButtonImports } from '@spartan-ng/helm/button';
import { HlmCardImports } from '@spartan-ng/helm/card';

@Component({
  imports: [HlmCardImports, HlmButtonImports],
  selector: 'app-home',
  styleUrl: './home.component.css',
  templateUrl: './home.component.html',
})
export class HomeComponent {
  protected readonly auth = inject(AuthService)
  protected readonly loggingOut = signal(false)

  protected async logout(): Promise<void> {
    this.loggingOut.set(true)
    await this.auth.logout()
  }
}
