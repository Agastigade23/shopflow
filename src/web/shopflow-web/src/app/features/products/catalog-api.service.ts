import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { Product } from '../../shared/models/api.models';
import { RuntimeConfigService } from '../../core/runtime-config.service';

@Injectable({ providedIn: 'root' })
export class CatalogApiService {
  private readonly http = inject(HttpClient);
  private readonly config = inject(RuntimeConfigService);

  list(filters: { search?: string; category?: string } = {}): Observable<Product[]> {
    let params = new HttpParams();
    if (filters.search) {
      params = params.set('search', filters.search);
    }
    if (filters.category) {
      params = params.set('category', filters.category);
    }

    return this.http.get<Product[]>(this.config.catalogUrl('catalog/products'), { params });
  }

  get(id: string): Observable<Product> {
    return this.http.get<Product>(
      this.config.catalogUrl(`catalog/products/${encodeURIComponent(id)}`),
    );
  }
}
