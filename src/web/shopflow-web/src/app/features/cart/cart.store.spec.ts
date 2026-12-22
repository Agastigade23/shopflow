import { TestBed } from '@angular/core/testing';
import { Product } from '../../shared/models/api.models';
import { CartStore } from './cart.store';

const product: Product = {
  id: 'mug',
  name: 'Stoneware Mug',
  description: 'A handmade mug.',
  category: 'Home',
  price: 24,
  currency: 'USD',
  imageUrl: null,
  inStock: 2,
};

describe('CartStore', () => {
  let cart: CartStore;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    cart = TestBed.inject(CartStore);
  });

  it('counts quantities and totals the subtotal', () => {
    cart.add(product);
    cart.add(product);
    cart.add(product);

    expect(cart.itemCount()).toBe(2);
    expect(cart.subtotal()).toBe(48);
  });

  it('removes a line when its quantity is set to zero', () => {
    cart.add(product);
    cart.setQuantity(product.id, 0);

    expect(cart.items()).toEqual([]);
    expect(cart.itemCount()).toBe(0);
  });
});
