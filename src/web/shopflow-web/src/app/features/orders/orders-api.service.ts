import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CreateOrderRequest, Order, ShippingAddress } from '../../shared/models/api.models';
import { RuntimeConfigService } from '../../core/runtime-config.service';

@Injectable({ providedIn: 'root' })
export class OrdersApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RuntimeConfigService);

  shippingAddress(): Observable<ShippingAddress | null> {
    return this.http.get<ShippingAddress | null>(this.config.url('orders/shipping-address'));
  }

  list(): Observable<Order[]> {
    return this.http.get<Order[]>(this.config.url('orders'));
  }

  get(id: string): Observable<Order> {
    return this.http.get<Order>(this.config.url(`orders/${encodeURIComponent(id)}`));
  }

  create(request: CreateOrderRequest): Observable<Order> {
    return this.http.post<Order>(this.config.url('orders'), request);
  }
}
