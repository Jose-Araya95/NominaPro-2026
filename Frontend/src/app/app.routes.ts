import { Routes } from '@angular/router';
import { authGuard, roleGuard } from './core/guards/auth.guard';
import { LoginComponent } from './features/auth/login/login.component';
import { MainLayoutComponent } from './shared/layout/main-layout.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { CatalogosComponent } from './features/admin/catalogos/catalogos.component';
import { EmpleadosComponent } from './features/admin/empleados/empleados.component';
import { UsuariosComponent } from './features/admin/usuarios/usuarios.component';
import { MiAsistenciaComponent } from './features/asistencia/mi-asistencia/mi-asistencia.component';
import { HistorialAsistenciaComponent } from './features/asistencia/historial/historial.component';
import { AsistenciaGeneralComponent } from './features/asistencia/general/general.component';
import { ResumenAsistenciaComponent } from './features/asistencia/resumen/resumen.component';
import { AjustarAsistenciaComponent } from './features/asistencia/ajustar/ajustar.component';
import { AjustesHistorialComponent } from './features/asistencia/ajustes-historial/ajustes-historial.component';
import { MisPermisosComponent } from './features/solicitudes/mis-permisos/mis-permisos.component';
import { MisVacacionesComponent } from './features/solicitudes/mis-vacaciones/mis-vacaciones.component';
import { MisHorasExtrasComponent } from './features/solicitudes/mis-horas-extras/mis-horas-extras.component';
import { GestionSolicitudesComponent } from './features/solicitudes/gestion-solicitudes/gestion-solicitudes.component';
import { ReporteHorasExtrasComponent } from './features/solicitudes/reporte-horas-extras/reporte-horas-extras.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  {
    path: '',
    component: MainLayoutComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      {
        path: 'asistencia/mi-asistencia',
        component: MiAsistenciaComponent
      },
      {
        path: 'asistencia/historial',
        component: HistorialAsistenciaComponent
      },
      {
        path: 'asistencia/general',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina', 'Jefatura'] },
        component: AsistenciaGeneralComponent
      },
      {
        path: 'asistencia/resumen',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina', 'Jefatura'] },
        component: ResumenAsistenciaComponent
      },
      {
        path: 'asistencia/ajustes/historial',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'] },
        component: AjustesHistorialComponent
      },
      {
        path: 'asistencia/ajustes',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'] },
        component: AjustarAsistenciaComponent
      },
      {
        path: 'solicitudes/mis-permisos',
        component: MisPermisosComponent
      },
      {
        path: 'solicitudes/mis-vacaciones',
        component: MisVacacionesComponent
      },
      {
        path: 'solicitudes/mis-horas-extras',
        component: MisHorasExtrasComponent
      },
      {
        path: 'solicitudes/equipo',
        canActivate: [roleGuard],
        data: { roles: ['Jefatura', 'RRHHNomina'], soloEquipo: true },
        component: GestionSolicitudesComponent
      },
      {
        path: 'solicitudes/administracion',
        canActivate: [roleGuard],
        data: { roles: ['RRHHNomina'], soloEquipo: false },
        component: GestionSolicitudesComponent
      },
      {
        path: 'solicitudes/horas-extras/reporte',
        canActivate: [roleGuard],
        data: { roles: ['Jefatura', 'RRHHNomina'] },
        component: ReporteHorasExtrasComponent
      },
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
      { path: 'nomina/planillas', canActivate: [roleGuard], data: { roles: ['RRHHNomina'], vista: 'planillas' },
        loadComponent: () => import('./features/nomina/nomina.component').then(m => m.NominaComponent) },
      { path: 'nomina/liquidaciones', canActivate: [roleGuard], data: { roles: ['RRHHNomina'], vista: 'liquidaciones' },
        loadComponent: () => import('./features/nomina/nomina.component').then(m => m.NominaComponent) },
      { path: 'nomina/boletas', data: { vista: 'boletas' },
        loadComponent: () => import('./features/nomina/nomina.component').then(m => m.NominaComponent) },
      { path: 'nomina/reporte', canActivate: [roleGuard], data: { roles: ['RRHHNomina'], vista: 'reporte' },
        loadComponent: () => import('./features/nomina/nomina.component').then(m => m.NominaComponent) },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: 'login' }
];
