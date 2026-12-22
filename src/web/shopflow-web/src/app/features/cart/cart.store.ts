import { computed, Injectable, signal } from '@angular/core';
import { Product } from '../../shared/models/api.models';

export interface CartLine {
  product: Product;
  quantity: number;
}

@Injectable({ providedIn: 'root' })
export class CartStore {
  private readonly lines = signal<CartLine[]>([]);

  readonly items = this.lines.asReadonly();
  readonly itemCount = computed(() => this.lines().reduce((sum, item) => sum + item.quantity, 0));
  readonly subtotal = computed(() =>
    this.lines().reduce((sum, item) => sum + item.product.price * item.quantity, 0),
  );

  add(product: Product): void {
    if (product.inStock < 1) {
      return;
    }

    this.lines.update((items) => {
      const existing = items.find((item) => item.product.id === product.id);
      if (!existing) {
        return [...items, { product, quantity: 1 }];
      }

      return items.map((item) =>
        item.product.id === product.id && item.quantity < product.inStock
          ? { ...item, quantity: item.quantity + 1 }
          : item,
      );
    });
  }

  setQuantity(productId: string, quantity: number): void {
    this.lines.update((items) => {
      if (quantity < 1) {
        return items.filter((item) => item.product.id !== productId);
      }

      return items.map((item) =>
        item.product.id === productId
          ? { ...item, quantity: Math.min(Math.floor(quantity), item.product.inStock) }
          : item,
      );
    });
  }

  remove(productId: string): void {
    this.lines.update((items) => items.filter((item) => item.product.id !== productId));
  }

  clear(): void {
    this.lines.set([]);
  }
}
