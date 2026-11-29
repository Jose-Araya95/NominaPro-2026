import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <div class="d-flex flex-column min-vh-100">
      <nav class="navbar navbar-dark bg-dark px-3 shadow-sm">
        <a class="navbar-brand fw-bold d-flex align-items-center gap-2" routerLink="/dashboard">
          <i class="bi bi-building-check text-info"></i>
          <span>NóminaPro 2026</span>
        </a>
        <div class="d-flex align-items-center gap-3 text-white">
          <div class="text-end">
            <div class="small fw-semibold">{{ authService.currentUser()?.nombre }}</div>
            <span class="badge bg-info text-dark" style="font-size: 0.7rem;">
              {{ authService.currentUser()?.rol }}
            </span>
          </div>
          <button class="btn btn-outline-light btn-sm" (click)="authService.logout()">
            <i class="bi bi-box-arrow-right me-1"></i>Salir
          </button>
        </div>
      </nav>

      <div class="container-fluid flex-grow-1">
        <div class="row h-100">
          <aside class="col-md-3 col-lg-2 bg-white border-end p-3">
            <ul class="nav nav-pills flex-column gap-1">
              <li class="nav-item">
                <a class="nav-link" routerLink="/dashboard" routerLinkActive="active">
                  <i class="bi bi-speedometer2 me-2"></i>Inicio
                </a>
              </li>

              <li class="nav-header text-uppercase text-muted small fw-bold mt-3 mb-1 px-2">
                Asistencia
              </li>
              <li class="nav-item">
                <a class="nav-link" routerLink="/asistencia/mi-asistencia" routerLinkActive="active">
                  <i class="bi bi-clock me-2"></i>Mi Asistencia
                </a>
              </li>
              <li class="nav-item">
                <a class="nav-link" routerLink="/asistencia/historial" routerLinkActive="active">
                  <i class="bi bi-calendar-week me-2"></i>Mi Historial
                </a>
              </li>
              @if (authService.hasRole(['RRHHNomina', 'Jefatura'])) {
                <li class="nav-item">
                  <a class="nav-link" routerLink="/asistencia/general" routerLinkActive="active">
                    <i class="bi bi-table me-2"></i>Asistencia General
                  </a>
                </li>
                <li class="nav-item">
                  <a class="nav-link" routerLink="/asistencia/resumen" routerLinkActive="active">
                    <i class="bi bi-bar-chart me-2"></i>Resumen Mensual
                  </a>
                </li>
              }
              @if (authService.hasRole(['RRHHNomina'])) {
                <li class="nav-item">
                  <a
                    class="nav-link"
                    routerLink="/asistencia/ajustes"
                    routerLinkActive="active"
                    [routerLinkActiveOptions]="{ exact: true }"
                  >
                    <i class="bi bi-pencil-square me-2"></i>Ajustar Asistencia
                  </a>
                </li>
                <li class="nav-item">
                  <a class="nav-link" routerLink="/asistencia/ajustes/historial" routerLinkActive="active">
                    <i class="bi bi-clock-history me-2"></i>Historial de Ajustes
                  </a>
                </li>
              }

              @if (authService.hasRole(['RRHHNomina'])) {
                <li class="nav-header text-uppercase text-muted small fw-bold mt-3 mb-1 px-2">
                  Administración Base
                </li>
                <li class="nav-item">
                  <a class="nav-link" routerLink="/admin/empleados" routerLinkActive="active">
                    <i class="bi bi-people me-2"></i>Empleados
                  </a>
                </li>
                <li class="nav-item">
                  <a class="nav-link" routerLink="/admin/usuarios" routerLinkActive="active">
                    <i class="bi bi-person-lock me-2"></i>Usuarios
                  </a>
                </li>
                <li class="nav-item">
                  <a class="nav-link" routerLink="/admin/catalogos" routerLinkActive="active">
                    <i class="bi bi-sliders me-2"></i>Catálogos y Ley
                  </a>
                </li>
              }
            </ul>
          </aside>

          <main class="col-md-9 col-lg-10 bg-light p-4">
            <router-outlet />
          </main>
        </div>
      </div>
    </div>
  `
})
export class MainLayoutComponent {
  authService = inject(AuthService);
}
