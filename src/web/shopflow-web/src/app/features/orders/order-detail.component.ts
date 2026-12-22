import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, concatMap, EMPTY, filter, map, switchMap, takeWhile, timer } from 'rxjs';
import { Order } from '../../shared/models/api.models';
import { OrdersApiService } from './orders-api.service';

@Component({
  imports: [CurrencyPipe, DatePipe, RouterLink],
  selector: 'app-order-detail',
  styleUrl: './order-pages.scss',
  templateUrl: './order-detail.component.html',
})
export class OrderDetailComponent {
  protected readonly order = signal<Order | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal(false);
  private readonly route = inject(ActivatedRoute);
  private readonly ordersApi = inject(OrdersApiService);
  private readonly destroyRef = inject(DestroyRef);

  constructor() {
    this.route.paramMap
      .pipe(
        map((params) => params.get('id')),
        filter((id): id is string => id !== null),
        switchMap((id) => {
          this.loading.set(true);
          this.loadError.set(false);
          this.order.set(null);
          return timer(0, 2500).pipe(
            concatMap(() => this.ordersApi.get(id)),
            takeWhile((order) => order.status === 'Pending' || order.status === 'Processing', true),
            catchError(() => {
              this.loading.set(false);
              this.loadError.set(true);
              return EMPTY;
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (order) => {
          this.order.set(order);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }
}
