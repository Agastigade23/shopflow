import { productImage } from '../../shared/product-images';
import { CurrencyPipe } from '@angular/common';
import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CartStore } from './cart.store';

@Component({
  imports: [CurrencyPipe, RouterLink],
  selector: 'app-cart-page',
  styleUrl: './cart-page.component.scss',
  templateUrl: './cart-page.component.html',
})
export class CartPageComponent {
  protected readonly imageFor = productImage;
  protected readonly cart = inject(CartStore);
}
