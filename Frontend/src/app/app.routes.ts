import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/auth.guard';
import { LoginComponent } from './features/auth/login/login.component';
import { MainLayoutComponent } from './shared/layout/main-layout.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { CatalogosComponent } from './features/admin/catalogos/catalogos.component';
import { EmpleadosComponent } from './features/admin/empleados/empleados.component';
import { UsuariosComponent } from './features/admin/usuarios/usuarios.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      {
        path: 'admin/empleados',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'] },
        component: EmpleadosComponent
      },
      {
        path: 'admin/usuarios',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'] },
        component: UsuariosComponent
      },
      {
        path: 'admin/catalogos',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'] },
        component: CatalogosComponent
      },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: 'login' }
];
