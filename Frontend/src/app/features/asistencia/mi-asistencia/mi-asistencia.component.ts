import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { AsistenciaService } from '../../../core/services/asistencia.service';
import { EmpleadoService } from '../../../core/services/empleado.service';
import { Empleado } from '../../../core/models/empleado.models';
import { MarcaAsistencia } from '../../../core/models/asistencia.models';
import { fechaLocalCR, horaLocalCR } from '../../../core/utils/asistencia-fechas';

@Component({
  selector: 'app-mi-asistencia',
  standalone: true,
  imports: [CommonModule, RouterLink],
  template: `
    <div class="d-flex justify-content-between align-items-center mb-3">
      <div>
        <h4 class="fw-bold mb-0">Mi Asistencia</h4>
        <small class="text-muted">Registro de entrada y salida de la jornada</small>
      </div>
      <div class="text-end">
        <div class="fw-semibold">{{ relojHora() }}</div>
        <small class="text-muted text-capitalize">{{ relojFecha() }}</small>
      </div>
    </div>

    @if (mensaje()) {
      <div class="alert alert-success alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-check-circle-fill me-1"></i> {{ mensaje() }}
        <button type="button" class="btn-close btn-sm" (click)="mensaje.set(null)"></button>
      </div>
    }

    @if (error()) {
      <div class="alert alert-danger alert-dismissible fade show py-2 small" role="alert">
        <i class="bi bi-exclamation-triangle-fill me-1"></i> {{ error() }}
        <button type="button" class="btn-close btn-sm" (click)="error.set(null)"></button>
      </div>
    }

    @if (entradaPendienteAnterior()) {
      <div class="alert alert-warning py-2 small" role="alert">
        <i class="bi bi-clock-history me-1"></i>
        Tiene una entrada pendiente de un día anterior. Revise su historial o registre la salida correspondiente.
      </div>
    }

    <div class="row g-3 mb-3">
      <div class="col-md-4">
        <div class="card border-0 shadow-sm h-100">
          <div class="card-body">
            <div class="text-muted small text-uppercase fw-semibold">Estado de la jornada</div>
            <div class="fs-5 fw-bold mt-1">{{ estadoJornada() }}</div>
            <div class="small text-muted mt-2">
              <div><i class="bi bi-clock me-1"></i>Entrada programada: {{ empleado()?.horario?.horaEntrada ?? '—' }}</div>
              <div><i class="bi bi-clock-history me-1"></i>Salida programada: {{ empleado()?.horario?.horaSalida ?? '—' }}</div>
            </div>
          </div>
        </div>
      </div>

      <div class="col-md-4">
        <div class="card border-0 shadow-sm h-100">
          <div class="card-body">
            <div class="text-muted small text-uppercase fw-semibold">Entrada de hoy</div>
            @if (entradaHoy()) {
              <div class="fs-5 fw-bold mt-1 text-success">
                {{ entradaHoy()!.fechaHora | date: 'HH:mm:ss' : '-0600' }}
              </div>
              <span class="badge" [class.bg-warning]="entradaHoy()!.esTardia" [class.text-dark]="entradaHoy()!.esTardia" [class.bg-success]="!entradaHoy()!.esTardia">
                {{ entradaHoy()!.esTardia ? 'Tardía (' + entradaHoy()!.minutosDesviacion + ' min)' : 'A tiempo' }}
              </span>
            } @else {
              <div class="fs-5 fw-bold mt-1 text-muted">Sin registrar</div>
              <span class="badge bg-secondary">Pendiente</span>
            }
          </div>
        </div>
      </div>

      <div class="col-md-4">
        <div class="card border-0 shadow-sm h-100">
          <div class="card-body">
            <div class="text-muted small text-uppercase fw-semibold">Salida de hoy</div>
            @if (salidaHoy()) {
              <div class="fs-5 fw-bold mt-1 text-success">
                {{ salidaHoy()!.fechaHora | date: 'HH:mm:ss' : '-0600' }}
              </div>
              <span class="badge" [class.bg-warning]="salidaHoy()!.esSalidaAnticipada" [class.text-dark]="salidaHoy()!.esSalidaAnticipada" [class.bg-success]="!salidaHoy()!.esSalidaAnticipada">
                {{ salidaHoy()!.esSalidaAnticipada ? 'Anticipada (' + salidaHoy()!.minutosDesviacion + ' min)' : 'Registrada' }}
              </span>
            } @else {
              <div class="fs-5 fw-bold mt-1 text-muted">{{ entradaPendiente() ? 'Pendiente' : 'Sin registrar' }}</div>
              <span class="badge bg-secondary">{{ entradaPendiente() ? 'Jornada en curso' : 'Pendiente' }}</span>
            }
          </div>
        </div>
      </div>
    </div>

    <div class="card border-0 shadow-sm mb-3">
      <div class="card-body d-flex flex-wrap align-items-center justify-content-between gap-3">
        <div>
          <div class="fw-semibold">Registrar marcación</div>
          <small class="text-muted">
            La fecha y hora se toman del servidor (hora de Costa Rica).
          </small>
        </div>
        <div class="d-flex gap-2">
          <button
            class="btn btn-success"
            [disabled]="registrando() || cargando() || entradaPendiente()"
            (click)="registrar('Entrada')"
          >
            <i class="bi bi-box-arrow-in-right me-1"></i>Registrar entrada
          </button>
          <button
            class="btn btn-danger"
            [disabled]="registrando() || cargando() || !entradaPendiente()"
            (click)="registrar('Salida')"
          >
            <i class="bi bi-box-arrow-right me-1"></i>Registrar salida
          </button>
        </div>
      </div>
    </div>

    <div class="card border-0 shadow-sm">
      <div class="card-header bg-white d-flex justify-content-between align-items-center">
        <span class="fw-bold">Últimas marcaciones</span>
        <a routerLink="/asistencia/historial" class="btn btn-sm btn-outline-primary">
          Ver historial completo
        </a>
      </div>
      <div class="card-body p-0">
        @if (cargando()) {
          <div class="p-3 text-center text-muted small">
            <span class="spinner-border spinner-border-sm me-2"></span>Cargando marcaciones...
          </div>
        } @else if (marcas().length === 0) {
          <div class="p-3 text-center text-muted small">No hay marcaciones registradas.</div>
        } @else {
          <div class="table-responsive">
            <table class="table table-hover align-middle mb-0 small">
              <thead class="table-light">
                <tr>
                  <th>Fecha y hora</th>
                  <th>Tipo</th>
                  <th>Incidencia</th>
                </tr>
              </thead>
              <tbody>
                @for (marca of marcas().slice(0, 10); track marca.id) {
                  <tr>
                    <td>{{ marca.fechaHora | date: 'dd/MM/yyyy HH:mm:ss' : '-0600' }}</td>
                    <td>
                      <span class="badge" [class.bg-success]="marca.tipoMarca === 'Entrada'" [class.bg-danger]="marca.tipoMarca === 'Salida'">
                        {{ marca.tipoMarca }}
                      </span>
                    </td>
                    <td>
                      @if (marca.esTardia) {
                        <span class="badge bg-warning text-dark">Tardía {{ marca.minutosDesviacion }} min</span>
                      } @else if (marca.esSalidaAnticipada) {
                        <span class="badge bg-warning text-dark">Salida anticipada {{ marca.minutosDesviacion }} min</span>
                      } @else {
                        <span class="text-muted">—</span>
                      }
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }
      </div>
    </div>
  `
})
export class MiAsistenciaComponent implements OnInit, OnDestroy {
  authService = inject(AuthService);
  private asistenciaService = inject(AsistenciaService);
  private empleadoService = inject(EmpleadoService);

  ahora = signal(new Date());
  empleado = signal<Empleado | null>(null);
  marcas = signal<MarcaAsistencia[]>([]);
  cargando = signal(false);
  registrando = signal(false);
  error = signal<string | null>(null);
  mensaje = signal<string | null>(null);

  private reloj?: ReturnType<typeof setInterval>;

  relojHora = computed(() => horaLocalCR(this.ahora()));
  relojFecha = computed(() =>
    new Intl.DateTimeFormat('es-CR', {
      timeZone: 'America/Costa_Rica',
      weekday: 'long',
      day: '2-digit',
      month: 'long',
      year: 'numeric'
    }).format(this.ahora())
  );

  marcasHoy = computed(() => {
    const hoy = fechaLocalCR(this.ahora());
    return this.marcas().filter((m) => fechaLocalCR(new Date(m.fechaHora)) === hoy);
  });

  entradaHoy = computed(() => this.marcasHoy().find((m) => m.tipoMarca === 'Entrada') ?? null);
  salidaHoy = computed(() =>
    [...this.marcasHoy()].reverse().find((m) => m.tipoMarca === 'Salida') ?? null
  );

  ultimaMarca = computed(() => this.marcas()[0] ?? null);
  entradaPendiente = computed(() => this.ultimaMarca()?.tipoMarca === 'Entrada');
  ultimaEsHoy = computed(() => {
    const ultima = this.ultimaMarca();
    return !!ultima && fechaLocalCR(new Date(ultima.fechaHora)) === fechaLocalCR(this.ahora());
  });
  entradaPendienteAnterior = computed(() => this.entradaPendiente() && !this.ultimaEsHoy());

  estadoJornada = computed(() => {
    if (this.entradaPendiente() && this.ultimaEsHoy()) return 'Jornada en curso';
    if (this.ultimaEsHoy() && this.ultimaMarca()?.tipoMarca === 'Salida') return 'Jornada finalizada';
    return 'Sin marcaciones hoy';
  });

  ngOnInit(): void {
    this.reloj = setInterval(() => this.ahora.set(new Date()), 1000);

    const empleadoId = this.authService.currentUser()?.empleadoId;
    if (!empleadoId) {
      this.error.set('Tu usuario no está vinculado a un empleado. Contactá a Recursos Humanos.');
      return;
    }

    this.empleadoService.getById(empleadoId).subscribe({
      next: (empleado) => this.empleado.set(empleado),
      error: (err) => this.error.set(this.mensajeError(err))
    });

    this.cargarMarcas();
  }

  ngOnDestroy(): void {
    if (this.reloj) clearInterval(this.reloj);
  }

  cargarMarcas(): void {
    this.cargando.set(true);
    this.asistenciaService.getMisMarcas().subscribe({
      next: (marcas) => {
        this.marcas.set(marcas);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.error.set(this.mensajeError(err));
      }
    });
  }

  registrar(tipo: 'Entrada' | 'Salida'): void {
    this.registrando.set(true);
    this.error.set(null);
    this.mensaje.set(null);

    const peticion =
      tipo === 'Entrada'
        ? this.asistenciaService.registrarEntrada()
        : this.asistenciaService.registrarSalida();

    peticion.subscribe({
      next: (marca) => {
        this.registrando.set(false);
        this.mensaje.set(
          `${tipo} registrada correctamente a las ${horaLocalCR(new Date(marca.fechaHora))}.`
        );
        this.cargarMarcas();
      },
      error: (err) => {
        this.registrando.set(false);
        this.error.set(this.mensajeError(err));
      }
    });
  }

  private mensajeError(err: any): string {
    return err?.error?.mensaje || err?.error?.title || 'No fue posible completar la operación.';
  }
}
