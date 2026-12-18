import { computed, Injectable, signal } from '@angular/core';

import { AuthSession } from '../../resident/domain/auth/auth-session';

const STORAGE_KEY = 'votaciones.resident.session';
const ALLOWED_ROLES = ['Residente', 'Propietario'];

@Injectable({ providedIn: 'root' })
export class AuthSessionService {
  private readonly sessionState = signal<AuthSession | null>(
    this.readFromStorage()
  );

  readonly session = this.sessionState.asReadonly();

  readonly isAuthenticated = computed(
    () => !!this.sessionState()?.token
  );

  readonly isResident = computed(() => {
    const rol = this.sessionState()?.rol;
    return ALLOWED_ROLES.includes(rol ?? '');
  });

  readonly residentName = computed(
    () => this.sessionState()?.nombreCompleto ?? ''
  );

  readonly currentConjuntoId = computed(
    () => this.sessionState()?.conjuntoId ?? null
  );

  readonly currentResidenteId = computed(
    () => this.sessionState()?.actorId ?? null
  );

  setSession(session: AuthSession): void {
    if (!ALLOWED_ROLES.includes(session.rol) || !session.token) {
      throw new Error('Sesión no válida para el portal de residentes.');
    }

    this.sessionState.set(session);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }

  clear(): void {
    this.sessionState.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  token(): string | null {
    return this.sessionState()?.token ?? null;
  }

  private readFromStorage(): AuthSession | null {
    const raw = localStorage.getItem(STORAGE_KEY);

    if (!raw) {
      return null;
    }

    try {
      const session = JSON.parse(raw) as AuthSession;

      const valid =
        !!session.token &&
        !!session.actorId &&
        !!session.conjuntoId &&
        ALLOWED_ROLES.includes(session.rol);

      if (!valid) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }

      return session;
    } catch {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }
  }
}
