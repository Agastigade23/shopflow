import { Component, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { CartStore } from '../cart/cart.store';
import { CatalogApiService } from './catalog-api.service';
import { Product } from '../../shared/models/api.models';
import { productVisual } from '../../shared/product-visual';
import { productImage } from '../../shared/product-images';

@Component({
  imports: [CurrencyPipe, RouterLink],
  selector: 'app-product-list',
  styleUrl: './product-list.component.scss',
  templateUrl: './product-list.component.html',
})
export class ProductListComponent {
  protected readonly products = signal<Product[]>([]);
  protected readonly categories = ['All', 'Home', 'Tech', 'Travel', 'Accessories', 'Outdoors'];
  protected readonly selectedCategory = signal('All');
  protected readonly search = signal('');
  protected readonly loading = signal(true);
  protected readonly loadError = signal(false);
  protected readonly visual = productVisual;
  protected readonly imageFor = productImage;
  protected readonly brokenImages = signal(new Set<string>());
  private readonly catalog = inject(CatalogApiService);
  private readonly cart = inject(CartStore);

  constructor() {
    this.loadProducts();
  }

  protected chooseCategory(category: string): void {
    this.selectedCategory.set(category);
    this.loadProducts();
  }

  protected updateSearch(event: Event): void {
    this.search.set((event.target as HTMLInputElement).value);
    this.loadProducts();
  }

  protected addToBag(product: Product): void {
    this.cart.add(product);
  }

  protected tryAgain(): void {
    this.loadProducts();
  }

  protected imageFailed(productId: string): void {
    this.brokenImages.update((current) => {
      const next = new Set(current);
      next.add(productId);
      return next;
    });
  }

  private loadProducts(): void {
    this.loading.set(true);
    this.loadError.set(false);
    const category = this.selectedCategory();
    this.catalog
      .list({
        search: this.search().trim(),
        category: category === 'All' ? undefined : category,
      })
      .subscribe({
        next: (products) => {
          this.products.set(products);
          this.loading.set(false);
        },
        error: () => {
          this.loading.set(false);
          this.loadError.set(true);
        },
      });
  }
}
