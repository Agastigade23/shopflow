import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { CurrencyPipe } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { catchError, filter, map, of, switchMap } from 'rxjs';
import { CartStore } from '../cart/cart.store';
import { CatalogApiService } from './catalog-api.service';
import { Product } from '../../shared/models/api.models';
import { productVisual } from '../../shared/product-visual';
import { productImage } from '../../shared/product-images';

@Component({
  imports: [CurrencyPipe, RouterLink],
  selector: 'app-product-detail',
  styleUrl: './product-detail.component.scss',
  templateUrl: './product-detail.component.html',
})
export class ProductDetailComponent {
  protected readonly product = signal<Product | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal(false);
  protected readonly notFound = signal(false);
  protected readonly visual = productVisual;
  protected readonly imageFor = productImage;
  protected readonly brokenImage = signal(false);
  private readonly route = inject(ActivatedRoute);
  private readonly catalog = inject(CatalogApiService);
  private readonly cart = inject(CartStore);
  private readonly destroyRef = inject(DestroyRef);

  constructor() {
    this.route.paramMap
      .pipe(
        map((params) => params.get('id')),
        filter((id): id is string => id !== null),
        switchMap((id) => {
          this.loading.set(true);
          this.loadError.set(false);
          this.notFound.set(false);
          this.brokenImage.set(false);
          this.product.set(null);
          return this.catalog.get(id).pipe(
            catchError((error: unknown) => {
              if (error instanceof HttpErrorResponse && error.status === 404) {
                this.notFound.set(true);
              } else {
                this.loadError.set(true);
              }
              return of(null);
            }),
          );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (product) => {
          this.product.set(product);
          this.loading.set(false);
        },
        error: () => this.loading.set(false),
      });
  }

  protected addToBag(product: Product): void {
    this.cart.add(product);
  }

  protected imageFailed(): void {
    this.brokenImage.set(true);
  }
}
