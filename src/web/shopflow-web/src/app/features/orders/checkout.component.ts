import { CurrencyPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { CartStore } from '../cart/cart.store';
import { AuthSession } from '../../core/auth-session.service';
import { CreateOrderRequest } from '../../shared/models/api.models';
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

  protected readonly cart = inject(CartStore);
  protected readonly submitting = signal(false);
  protected readonly form = this.formBuilder.nonNullable.group({
    name: [this.session.user()?.name ?? '', Validators.required],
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

    const values = this.form.getRawValue();
    const request: CreateOrderRequest = {
      items: this.cart.items().map(({ product, quantity }) => ({
        productId: product.id,
        quantity,
      })),
      shippingAddress: values,
    };

    this.submitting.set(true);
    this.ordersApi
      .create(request)
      .pipe(finalize(() => this.submitting.set(false)))
      .subscribe({
        next: (order) => {
          this.cart.clear();
          void this.router.navigate(['/orders', order.id]);
        },
      });
  }
}
