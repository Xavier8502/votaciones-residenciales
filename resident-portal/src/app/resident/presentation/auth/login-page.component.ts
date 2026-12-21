import { CommonModule } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  LucideArrowRight,
  LucideBadgeCheck,
  LucideLockKeyhole,
  LucideSmartphone
} from '@lucide/angular';

import { AuthSessionService } from '../../../core/auth/auth-session.service';
import { LoginCredentials, LoginResult } from '../../domain/auth/auth-session';
import { LoginCommand } from '../../application/auth/auth.cqrs';
import { CommandBus } from '../../application/cqrs/command-bus';

@Component({
  selector: 'app-login-page',
  imports: [
    CommonModule,
    ReactiveFormsModule,
    LucideArrowRight,
    LucideBadgeCheck,
    LucideLockKeyhole,
    LucideSmartphone
  ],
  templateUrl: './login-page.component.html',
  styleUrl: './login-page.component.scss'
})
export class LoginPageComponent {
  private readonly fb = inject(FormBuilder);
  private readonly commandBus = inject(CommandBus);
  private readonly router = inject(Router);
  private readonly session = inject(AuthSessionService);

  readonly submitting = signal(false);
  readonly error = signal('');

  readonly form = this.fb.nonNullable.group({
    cedula: ['', [
      Validators.required,
      Validators.minLength(5)
    ]],
    pin: ['', [
      Validators.required,
      Validators.minLength(4),
      Validators.maxLength(6)
    ]]
  });

  constructor() {
    if (this.session.isAuthenticated() && this.session.isResident()) {
      void this.router.navigateByUrl('/app/inicio');
    }
  }

  submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.error.set('');

    const credentials: LoginCredentials = this.form.getRawValue();

    this.commandBus
      .execute<LoginResult>(new LoginCommand(credentials))
      .subscribe({
        next: (result: LoginResult) => {
          this.submitting.set(false);

          if (!result.token) {
            this.error.set('La API no devolvió un token válido.');
            return;
          }

          if (!this.session.isResident()) {
            this.session.clear();
            this.error.set('El usuario no tiene acceso al portal de residentes.');
            return;
          }

          void this.router.navigateByUrl('/app/inicio');
        },
        error: (error: Error) => {
          this.submitting.set(false);
          this.error.set(
            error.message || 'No fue posible iniciar sesión.'
          );
        }
      });
  }
}
