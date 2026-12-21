import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs/operators';

interface ConjuntoOption {
  id: string;
  nombre: string;
  activo: boolean;
}

interface AsignacionDto {
  conjuntoId: string;
  nombre?: string | null;
  activo: boolean;
  conjuntoActivo: boolean;
}

interface AdministradorDto {
  id: string;
  cedula: string;
  nombre: string;
  apellido: string;
  activo: boolean;
  conjuntos: AsignacionDto[];
}

@Component({
  selector: 'app-asignaciones-page',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './asignaciones-page.component.html',
  styleUrl: './asignaciones-page.component.scss'
})
export class AsignacionesPageComponent {
  private readonly http = inject(HttpClient);

  readonly administradores = signal<AdministradorDto[]>([]);
  readonly conjuntos = signal<ConjuntoOption[]>([]);
  readonly cargando = signal(false);
  readonly guardando = signal(false);
  readonly error = signal('');
  readonly mensaje = signal('');

  administradorId = '';
  conjuntoId = '';

  constructor() {
    this.cargarDatos();
  }

  cargarDatos(): void {
    this.cargando.set(true);
    this.error.set('');
    this.mensaje.set('');

    let administradoresCargados = false;
    let conjuntosCargados = false;

    const finalizarCarga = (): void => {
      if (administradoresCargados && conjuntosCargados) {
        this.cargando.set(false);
      }
    };

    this.http.get<unknown>('/api/adminconjuntos').subscribe({
      next: (response) => {
        const data = this.extraerLista<AdministradorDto>(response);
        this.administradores.set(
          data.map((admin) => ({
            ...admin,
            conjuntos: admin.conjuntos ?? []
          }))
        );

        administradoresCargados = true;
        finalizarCarga();
      },
      error: (err) => {
        this.error.set(
          err?.error?.error ??
          err?.error?.Error ??
          'No fue posible cargar los administradores. Verifica el endpoint /api/adminconjuntos.'
        );
        administradoresCargados = true;
        finalizarCarga();
      }
    });

    this.http.get<unknown>('/api/conjuntos').subscribe({
      next: (response) => {
        const data = this.extraerLista<Record<string, unknown>>(response);
        this.conjuntos.set(
          data.map((item) => ({
            id: String(item['id'] ?? item['Id'] ?? ''),
            nombre: String(item['nombre'] ?? item['Nombre'] ?? ''),
            activo: Boolean(item['activo'] ?? item['Activo'] ?? false)
          })).filter((item) => item.id && item.nombre && item.activo)
        );

        conjuntosCargados = true;
        finalizarCarga();
      },
      error: () => {
        this.error.update((current) =>
          current
            ? `${current} Además, no fue posible cargar los conjuntos.`
            : 'No fue posible cargar los conjuntos. Verifica el endpoint /api/conjuntos.'
        );
        conjuntosCargados = true;
        finalizarCarga();
      }
    });
  }

  asignar(): void {
    if (!this.administradorId || !this.conjuntoId || this.guardando()) {
      this.error.set('Selecciona un administrador y un conjunto residencial.');
      return;
    }

    const administrador = this.administradores().find(
      (item) => item.id === this.administradorId
    );

    if (!administrador?.activo) {
      this.error.set('El administrador seleccionado está inactivo.');
      return;
    }

    const yaAsignado = administrador.conjuntos.some(
      (item) =>
        item.conjuntoId === this.conjuntoId &&
        item.activo &&
        item.conjuntoActivo
    );

    if (yaAsignado) {
      this.error.set('El administrador ya tiene una asignación activa para ese conjunto.');
      return;
    }

    this.guardando.set(true);
    this.error.set('');
    this.mensaje.set('');

    this.http.post('/api/adminconjuntos/asignaciones', {
      adminConjuntoId: this.administradorId,
      conjuntoId: this.conjuntoId
    }).pipe(
      finalize(() => this.guardando.set(false))
    ).subscribe({
      next: () => {
        this.administradorId = '';
        this.conjuntoId = '';
        this.cargarDatos();
        this.mensaje.set('Asignación creada correctamente.');
      },
      error: (err) => {
        this.error.set(
          err?.error?.error ??
          err?.error?.Error ??
          'No fue posible crear la asignación. Verifica los permisos y los datos enviados.'
        );
      }
    });
  }

  nombreAdministrador(admin: AdministradorDto): string {
    return `${admin.nombre ?? ''} ${admin.apellido ?? ''}`.trim() || admin.cedula;
  }

  conjuntosActivos(admin: AdministradorDto): string {
    const nombres = admin.conjuntos
      .filter((item) => item.activo && item.conjuntoActivo)
      .map((item) => item.nombre)
      .filter((nombre): nombre is string => !!nombre);

    return nombres.length ? nombres.join(', ') : 'Sin conjuntos activos';
  }

  private extraerLista<T>(response: unknown): T[] {
    if (Array.isArray(response)) {
      return response as T[];
    }

    if (response && typeof response === 'object') {
      const objeto = response as Record<string, unknown>;
      const lista =
        objeto['datos'] ??
        objeto['Datos'] ??
        objeto['data'] ??
        objeto['Data'] ??
        objeto['items'] ??
        objeto['Items'];

      if (Array.isArray(lista)) {
        return lista as T[];
      }
    }

    return [];
  }
}
