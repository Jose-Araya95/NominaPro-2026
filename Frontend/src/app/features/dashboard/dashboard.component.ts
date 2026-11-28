import { Component, inject } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  template: `
    <div class="card border-0 shadow-sm">
      <div class="card-body p-4">
        <h4 class="fw-bold mb-2">Bienvenido, {{ authService.currentUser()?.nombre }}</h4>
        <p class="text-muted mb-0">
          Sesión iniciada con correo <strong>{{ authService.currentUser()?.correo }}</strong>
          y perfil <strong>{{ authService.currentUser()?.rol }}</strong>.
        </p>
      </div>
    </div>
  `
})
export class DashboardComponent {
  authService = inject(AuthService);
}
