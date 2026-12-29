import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthApiService } from '../auth/auth-api.service';
import { CartStore } from '../cart/cart.store';
import { AuthSession } from '../../core/auth-session.service';
import { CreateOrderRequest, Order } from '../../shared/models/api.models';
import { OrdersApiService } from './orders-api.service';

@Component({
  imports: [CurrencyPipe, ReactiveFormsModule, RouterLink],
  selector: 'app-checkout',
  styleUrl: './order-pages.scss',
  templateUrl: './checkout.component.html',
})
export class CheckoutComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly router = inject(Router);
  private readonly session = inject(AuthSession);
  private readonly auth = inject(AuthApiService);

  protected readonly cart = inject(CartStore);
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group({
    name: [this.session.user()?.name ?? '', Validators.required],
    phoneNumber: [this.session.user()?.phoneNumber ?? '', [Validators.required, Validators.pattern(/^\+[1-9]\d{7,14}$/)]],
    addressLine1: ['', Validators.required],
    addressLine2: [''],
    city: ['', Validators.required],
    region: ['', Validators.required],
    postalCode: ['', Validators.required],
    country: ['United States', Validators.required],
  });

  protected readonly loadingAddress = signal(true);
  protected readonly addressLoadError = signal(false);

  constructor() {
    this.ordersApi.shippingAddress().pipe(finalize(() => this.loadingAddress.set(false))).subscribe({
      next: (address) => {
        if (address) this.form.patchValue({ ...address, addressLine2: address.addressLine2 ?? '' });
      },
      error: () => this.addressLoadError.set(true),
    });
  }

  protected placeOrder(): void {
    if (this.loadingAddress() || this.addressLoadError() || this.form.invalid || this.submitting() || this.cart.items().length === 0) {
      this.form.markAllAsTouched();
      return;
    }

    const { phoneNumber, ...values } = this.form.getRawValue();
    const request: CreateOrderRequest = {
      items: this.cart.items().map(({ product, quantity }) => ({
        productId: product.id,
        quantity,
      })),
      shippingAddress: values,
    };

    this.errorMessage.set('');
    this.submitting.set(true);
    const currentUser = this.session.user();
    const profileChanged = phoneNumber !== (currentUser?.phoneNumber ?? '');
    if (!profileChanged) {
      this.placeOrderRequest(request);
      return;
    }

    this.auth.updateProfile({
      name: values.name,
      username: currentUser?.username ?? values.name.toLowerCase().replace(/[^a-z0-9_.-]+/g, '-'),
      email: currentUser?.email ?? '',
      phoneNumber,
    }).subscribe({
      next: () => this.placeOrderRequest(request),
      error: () => {
        this.submitting.set(false);
        this.errorMessage.set('Could not save your profile. Please try again.');
      },
    });
  }

  private placeOrderRequest(request: CreateOrderRequest): void {
    this.ordersApi.create(request).pipe(
      finalize(() => this.submitting.set(false)),
    ).subscribe({
      next: (order: Order) => {
        this.cart.clear();
        void this.router.navigate(['/orders', order.id]);
      },
      error: () => this.errorMessage.set('Could not place the order. Please try again.'),
    });
  }
}
