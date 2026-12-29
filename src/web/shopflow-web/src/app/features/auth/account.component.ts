import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize, take } from 'rxjs';
import { AuthSession } from '../../core/auth-session.service';
import { AuthApiService } from './auth-api.service';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  selector: 'app-account',
  styleUrl: './account.component.scss',
  templateUrl: './account.component.html',
})
export class AccountComponent {
  private readonly auth = inject(AuthApiService);
  private readonly session = inject(AuthSession);
  private readonly formBuilder = inject(FormBuilder);

  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group({
    name: [this.session.user()?.name ?? '', [Validators.required, Validators.maxLength(100)]],
    username: [
      this.session.user()?.username ?? '',
      [Validators.required, Validators.minLength(3), Validators.maxLength(50), Validators.pattern(/^[a-zA-Z0-9_.-]+$/)],
    ],
    email: [
      this.session.user()?.email ?? '',
      [Validators.required, Validators.email, Validators.maxLength(254)],
    ],
    phoneNumber: [
      this.session.user()?.phoneNumber ?? '',
      [Validators.pattern(/^\+[1-9]\d{7,14}$/)],
    ],
  });

  constructor() {
    this.auth.currentProfile().pipe(take(1)).subscribe({
      next: (profile) => {
        this.form.patchValue({
          name: profile.name,
          username: profile.username,
          email: profile.email,
          phoneNumber: profile.phoneNumber ?? '',
        });
      },
      error: () => {
        this.errorMessage.set('Could not load the latest account information.');
      },
    });
  }

  protected save(): void {
    if (this.form.invalid || this.saving()) {
      this.form.markAllAsTouched();
      return;
    }

    this.saved.set(false);
    this.errorMessage.set('');
    this.saving.set(true);
    const value = this.form.getRawValue();
    this.auth.updateProfile({
      name: value.name,
      username: value.username,
      email: value.email,
      phoneNumber: value.phoneNumber || null,
    }).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.saved.set(true),
      error: () => this.errorMessage.set('Could not update your account. Please try again.'),
    });
  }
}
