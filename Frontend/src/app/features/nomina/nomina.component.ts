import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { HttpErrorResponse } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { NominaService } from '../../core/services/nomina.service';
import { CatalogoService } from '../../core/services/catalogo.service';
import { EmpleadoService } from '../../core/services/empleado.service';
import { Departamento, MotivoLiquidacion } from '../../core/models/catalogo.models';
import { Empleado } from '../../core/models/empleado.models';
import {
  Boleta,
  DetallePlanilla,
  DocumentoNomina,
  Liquidacion,
  Planilla,
  ResumenNomina,
  Rubro,
} from '../../core/models/nomina.models';

@Component({
  selector: 'app-nomina',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './nomina.component.html',
})
export class NominaComponent implements OnInit {
  private nomina = inject(NominaService);
  private catalogos = inject(CatalogoService);
  private personal = inject(EmpleadoService);
  readonly vista: 'planillas' | 'liquidaciones' | 'boletas' | 'reporte' =
    inject(ActivatedRoute).snapshot.data['vista'];
  readonly ocupado = signal(false);
  readonly error = signal('');
  readonly planes = signal<Planilla[]>([]);
  readonly bajas = signal<Liquidacion[]>([]);
  readonly boletas = signal<Boleta[]>([]);
  readonly informe = signal<ResumenNomina[]>([]);
  readonly empleados = signal<Empleado[]>([]);
  readonly motivos = signal<MotivoLiquidacion[]>([]);
  readonly departamentos = signal<Departamento[]>([]);
  readonly seleccionado = signal<DocumentoNomina | null>(null);
  readonly detalles = signal<DetallePlanilla[]>([]);
  readonly rubros = signal<Rubro[]>([]);
  readonly tituloDetalle = signal('');
  plan = { desde: '', frecuencia: 'Mensual' };
  baja = {
    empleadoId: '',
    motivoId: '',
    fechaSalida: '',
    pendienteDesde: '',
    preavisoTrabajado: false,
    brutoAnteriorAlSistema: 0,
    promedioDiarioHistorico: null as number | null,
  };
  filtro = { desde: '', hasta: '', departamentoId: '' };

  totalRubros() {
    return this.rubros().reduce((total, r) => total + (r.deduccion ? -r.monto : r.monto), 0);
  }

  ngOnInit() {
    void this.ejecutar(async () => {
      if (this.vista === 'liquidaciones') {
        this.empleados.set((await firstValueFrom(this.personal.getAll())).filter((e) => e.activo));
        this.motivos.set(await firstValueFrom(this.catalogos.getMotivosLiquidacion()));
      }
      if (this.vista === 'reporte')
        this.departamentos.set(await firstValueFrom(this.catalogos.getDepartamentos()));
      await this.cargar();
    });
  }

  async ejecutar(operacion: () => Promise<void>) {
    if (this.ocupado()) return;
    this.ocupado.set(true);
    this.error.set('');
    try {
      await operacion();
    } catch (e) {
      this.error.set(
        e instanceof HttpErrorResponse
          ? e.error?.mensaje || e.error?.title || 'No se pudo completar la operación.'
          : 'No se pudo cargar la información.',
      );
    } finally {
      this.ocupado.set(false);
    }
  }

  private async cargar() {
    switch (this.vista) {
      case 'planillas':
        this.planes.set(await this.nomina.consultar<Planilla[]>('planillas'));
        break;
      case 'liquidaciones':
        this.bajas.set(await this.nomina.consultar<Liquidacion[]>('liquidaciones'));
        break;
      case 'boletas':
        this.boletas.set(await this.nomina.consultar<Boleta[]>('boletas/mis-boletas'));
        break;
      case 'reporte': {
        this.informe.set(await this.nomina.reporte(this.filtro));
      }
    }
  }
  filtrar() {
    return this.ejecutar(() => this.cargar());
  }

  crear() {
    return this.ejecutar(async () => {
      const dto = this.vista === 'planillas' ? this.plan : this.baja;
      const nuevo = await this.nomina.crear(this.vista, dto);
      await this.cargar();
      await this.abrir(nuevo.id);
    });
  }

  ver(id: string) {
    return this.ejecutar(() => this.abrir(id));
  }
  private async abrir(id: string) {
    this.rubros.set([]);
    if (this.vista === 'planillas') {
      const r = await this.nomina.consultar<{ planilla: Planilla; detalles: DetallePlanilla[] }>(
        'planillas/' + id,
      );
      this.seleccionado.set(r.planilla);
      this.tituloDetalle.set('Planilla del ' + r.planilla.desde + ' al ' + r.planilla.hasta);
      this.detalles.set(r.detalles);
    } else if (this.vista === 'liquidaciones') {
      const l = await this.nomina.consultar<Liquidacion>('liquidaciones/' + id);
      this.seleccionado.set(l);
      this.tituloDetalle.set(l.nombre + ' · ' + l.motivo);
      this.rubros.set(l.rubros);
    } else {
      const b = await this.nomina.consultar<Boleta>('boletas/' + id);
      this.seleccionado.set({ id, estado: '' });
      this.tituloDetalle.set('Boleta del ' + b.detalle.desde + ' al ' + b.detalle.hasta);
      this.rubros.set(b.detalle.rubros);
    }
  }

  accion(accion: 'calcular' | 'aprobar' | 'pagar') {
    const id = this.seleccionado()?.id;
    if (!id) return;
    if (
      accion !== 'calcular' &&
      !window.confirm(
        accion === 'aprobar'
          ? '¿Aprobar el cálculo definitivo?' +
              (this.vista === 'liquidaciones' ? ' El empleado quedará inactivo.' : '')
          : '¿Registrar el pago de este documento?',
      )
    )
      return;
    return this.ejecutar(async () => {
      await this.nomina.transicion(this.vista, id, accion);
      await this.cargar();
      await this.abrir(id);
    });
  }

  pdf(id: string) {
    return this.ejecutar(async () => {
      const blob = await this.nomina.pdf(this.vista, id);
      const url = URL.createObjectURL(blob);
      const enlace = document.createElement('a');
      enlace.href = url;
      enlace.download = this.vista + '-' + id + '.pdf';
      enlace.click();
      setTimeout(() => URL.revokeObjectURL(url), 1000);
    });
  }
}
