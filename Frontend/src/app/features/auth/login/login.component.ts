import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  template: `
    <div class="min-vh-100 d-flex align-items-center justify-content-center bg-light">
      <div class="card shadow-sm border-0" style="width: 100%; max-width: 420px;">
        <div class="card-body p-4 p-md-5">
          <div class="text-center mb-4">
            <div class="bg-primary text-white rounded-circle d-inline-flex align-items-center justify-content-center mb-3" style="width: 56px; height: 56px;">
              <i class="bi bi-building-check fs-3"></i>
            </div>
            <h4 class="fw-bold mb-1">NóminaPro 2026</h4>
            <p class="text-muted small">TechSolutions S.A. · Gestión de Talento y Planilla</p>
          </div>

          @if (errorMessage()) {
            <div class="alert alert-danger py-2 small" role="alert">
              <i class="bi bi-exclamation-triangle-fill me-1"></i> {{ errorMessage() }}
            </div>
          }

          <form [formGroup]="loginForm" (ngSubmit)="onSubmit()">
            <div class="mb-3">
              <label class="form-label fw-semibold small">Correo electrónico</label>
              <input
                type="email"
                class="form-control"
                formControlName="correo"
                placeholder="usuario@nominapro.com"
                [class.is-invalid]="loginForm.get('correo')?.invalid && loginForm.get('correo')?.touched"
              />
              <div class="invalid-feedback">Ingresá un correo electrónico válido.</div>
            </div>

            <div class="mb-4">
              <label class="form-label fw-semibold small">Contraseña</label>
              <input
                type="password"
                class="form-control"
                formControlName="password"
                placeholder="••••••••"
                [class.is-invalid]="loginForm.get('password')?.invalid && loginForm.get('password')?.touched"
              />
              <div class="invalid-feedback">La contraseña es obligatoria.</div>
            </div>

            <button type="submit" class="btn btn-primary w-100 py-2 fw-semibold" [disabled]="loading()">
              @if (loading()) {
                <span class="spinner-border spinner-border-sm me-2"></span>Ingresando...
              } @else {
                Iniciar Sesión
              }
            </button>
          </form>
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  private fb = inject(FormBuilder);
  private authService = inject(AuthService);
  private router = inject(Router);

  loading = signal(false);
  errorMessage = signal<string | null>(null);

  loginForm = this.fb.nonNullable.group({
    correo: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  onSubmit(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    this.authService.login(this.loginForm.getRawValue()).subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/dashboard']);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(
          err.error?.mensaje || 'No se pudo iniciar sesión. Verificá tus credenciales o que el Backend esté encendido.'
        );
      }
    });
  }
}
