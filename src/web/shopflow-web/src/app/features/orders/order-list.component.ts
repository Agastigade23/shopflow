import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Order } from '../../shared/models/api.models';
import { OrdersApiService } from './orders-api.service';

@Component({
  imports: [CurrencyPipe, DatePipe, RouterLink],
  selector: 'app-order-list',
  styleUrl: './order-pages.scss',
  templateUrl: './order-list.component.html',
})
export class OrderListComponent {
  protected readonly orders = signal<Order[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadError = signal(false);
  private readonly ordersApi = inject(OrdersApiService);

  constructor() {
    this.loadOrders();
  }

  protected tryAgain(): void {
    this.loadOrders();
  }

  private loadOrders(): void {
    this.loading.set(true);
    this.loadError.set(false);
    this.ordersApi.list().subscribe({
      next: (orders) => {
        this.orders.set(orders);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.loadError.set(true);
      },
    });
  }
}
