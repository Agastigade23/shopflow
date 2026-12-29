import { computed, Injectable, signal } from '@angular/core';
import { AuthResponse, AuthUser } from '../shared/models/api.models';

const storageKeys = {
  token: 'shopflow.access-token',
  id: 'shopflow.user-id',
  name: 'shopflow.user-name',
  email: 'shopflow.user-email',
  username: 'shopflow.user-username',
  phone: 'shopflow.user-phone',
};

function readSessionValue(key: string): string | null {
  return typeof window === 'undefined' ? null : window.sessionStorage.getItem(key);
}

@Injectable({ providedIn: 'root' })
export class AuthSession {
  private readonly tokenState = signal(readSessionValue(storageKeys.token));
  private readonly userIdState = signal(readSessionValue(storageKeys.id));
  private readonly nameState = signal(readSessionValue(storageKeys.name));
  private readonly emailState = signal(readSessionValue(storageKeys.email));
  private readonly usernameState = signal(readSessionValue(storageKeys.username));

  private readonly phoneState = signal(readSessionValue(storageKeys.phone));

  readonly token = this.tokenState.asReadonly();
  readonly isAuthenticated = computed(() => Boolean(this.tokenState()));
  readonly user = computed<AuthUser | null>(() => {
    const id = this.userIdState();
    const name = this.nameState();
    const email = this.emailState();
    return id && name && email
      ? {
          id,
          name,
          email,
          username: this.usernameState() ?? undefined,
          phoneNumber: this.phoneState(),
        }
      : null;
  });

  startSession(response: AuthResponse): void {
    this.tokenState.set(response.accessToken);
    this.userIdState.set(response.user.id);
    this.nameState.set(response.user.name);
    this.emailState.set(response.user.email);
    this.usernameState.set(response.user.username ?? null);
    this.phoneState.set(response.user.phoneNumber ?? null);

    if (typeof window !== 'undefined') {
      window.sessionStorage.setItem(storageKeys.token, response.accessToken);
      window.sessionStorage.setItem(storageKeys.id, response.user.id);
      window.sessionStorage.setItem(storageKeys.name, response.user.name);
      window.sessionStorage.setItem(storageKeys.email, response.user.email);
      if (response.user.username) window.sessionStorage.setItem(storageKeys.username, response.user.username);
      else window.sessionStorage.removeItem(storageKeys.username);
      if (response.user.phoneNumber) window.sessionStorage.setItem(storageKeys.phone, response.user.phoneNumber);
      else window.sessionStorage.removeItem(storageKeys.phone);
    }
  }

  clear(): void {
    this.tokenState.set(null);
    this.userIdState.set(null);
    this.nameState.set(null);
    this.emailState.set(null);
    this.usernameState.set(null);
    this.phoneState.set(null);

    if (typeof window !== 'undefined') {
      Object.values(storageKeys).forEach((key) => window.sessionStorage.removeItem(key));
    }
  }
}
