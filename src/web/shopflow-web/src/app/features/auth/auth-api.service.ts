import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { tap } from 'rxjs';
import { AuthResponse, LoginRequest, RegisterRequest } from '../../shared/models/api.models';
import { AuthSession } from '../../core/auth-session.service';
import { RuntimeConfigService } from '../../core/runtime-config.service';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RuntimeConfigService);
  private readonly session = inject(AuthSession);

  login(request: LoginRequest) {
    return this.http
      .post<AuthResponse>(this.config.identityUrl('identity/auth/login'), request)
      .pipe(tap((response) => this.session.startSession(response)));
  }

  updatePhone(phoneNumber: string) {
    return this.http.put<AuthResponse>(this.config.identityUrl('identity/auth/profile/phone'), { phoneNumber })
      .pipe(tap((response) => this.session.startSession(response)));
  }

  register(request: RegisterRequest) {
    return this.http
      .post<AuthResponse>(this.config.identityUrl('identity/auth/register'), request)
      .pipe(tap((response) => this.session.startSession(response)));
  }
}
