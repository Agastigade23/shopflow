import { http, HttpResponse } from 'msw';
import {
  AuthResponse,
  AuthUser,
  CreateOrderRequest,
  Order,
  OrderStatus,
  Product,
  RegisterRequest,
} from '../shared/models/api.models';

interface MockUser extends AuthUser {
  password: string;
}

const usersKey = 'shopflow.mock-users';
const ordersKey = 'shopflow.mock-orders';

const products: Product[] = [
  {
    id: 'studio-headphones',
    name: 'Studio Headphones',
    description: 'Warm, balanced sound with all-day comfort and a beautifully simple silhouette.',
    category: 'Tech',
    price: 148,
    currency: 'USD',
    imageUrl: null,
    inStock: 18,
  },
  {
    id: 'pour-over-set',
    name: 'Ceramic Pour-over Set',
    description: 'A slow-morning essential, shaped by hand and finished in a soft stone glaze.',
    category: 'Home',
    price: 64,
    currency: 'USD',
    imageUrl: null,
    inStock: 12,
  },
  {
    id: 'weekender-duffel',
    name: 'Weekender Duffel',
    description: 'Room for one more adventure, in durable canvas with thoughtful pockets.',
    category: 'Travel',
    price: 118,
    currency: 'USD',
    imageUrl: null,
    inStock: 7,
  },
  {
    id: 'everyday-watch',
    name: 'Everyday Watch',
    description: 'A quiet, considered timepiece with a brushed steel case and soft leather strap.',
    category: 'Accessories',
    price: 186,
    currency: 'USD',
    imageUrl: null,
    inStock: 9,
  },
  {
    id: 'linen-throw',
    name: 'Washed Linen Throw',
    description: 'Relaxed European linen that gets softer with every slow Sunday.',
    category: 'Home',
    price: 92,
    currency: 'USD',
    imageUrl: null,
    inStock: 15,
  },
  {
    id: 'desk-lamp',
    name: 'Arc Desk Lamp',
    description: 'A warm pool of light for late-night ideas, with a sculptural ceramic base.',
    category: 'Home',
    price: 132,
    currency: 'USD',
    imageUrl: null,
    inStock: 5,
  },
  {
    id: 'trail-bottle',
    name: 'Trail Bottle',
    description: 'Lightweight, leakproof, and ready to go wherever the day takes you.',
    category: 'Outdoors',
    price: 38,
    currency: 'USD',
    imageUrl: null,
    inStock: 22,
  },
  {
    id: 'canvas-crossbody',
    name: 'Canvas Crossbody',
    description: 'A hands-free everyday companion in sturdy cotton canvas.',
    category: 'Travel',
    price: 72,
    currency: 'USD',
    imageUrl: null,
    inStock: 11,
  },
];

const demoUser: MockUser = {
  id: 'demo-user',
  name: 'Alex Morgan',
  username: 'alex',
  email: 'demo@shopflow.local',
  password: 'demo123',
};

function readState<T>(key: string, initialValue: T): T {
  const storedValue = window.localStorage.getItem(key);
  return storedValue ? (JSON.parse(storedValue) as T) : initialValue;
}

function writeState<T>(key: string, value: T): void {
  window.localStorage.setItem(key, JSON.stringify(value));
}

function problem(status: number, title: string, detail: string) {
  return HttpResponse.json(
    { status, title, detail },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

function toAuthResponse(user: MockUser): AuthResponse {
  const { password: _password, ...profile } = user;
  return { user: profile, accessToken: `mock.${user.id}`, tokenType: 'Bearer' };
}

function authenticatedUser(request: Request): MockUser | null {
  const token = request.headers.get('authorization')?.replace(/^Bearer\s+/i, '');
  if (!token?.startsWith('mock.')) {
    const id = window.sessionStorage.getItem('shopflow.user-id');
    const name = window.sessionStorage.getItem('shopflow.user-name');
    const email = window.sessionStorage.getItem('shopflow.user-email');
    return token && id && name && email ? { id, name, email, password: '' } : null;
  }

  const userId = token.slice('mock.'.length);
  return readState<MockUser[]>(usersKey, [demoUser]).find((user) => user.id === userId) ?? null;
}

function currentStatus(order: Order): OrderStatus {
  const elapsed = Date.now() - new Date(order.createdAt).getTime();
  if (elapsed >= 4500) {
    return 'Completed';
  }
  return elapsed >= 1200 ? 'Processing' : 'Pending';
}

function refreshedOrders(): Order[] {
  const orders = readState<Order[]>(ordersKey, []);
  const refreshed = orders.map((order) => ({ ...order, status: currentStatus(order) }));
  writeState(ordersKey, refreshed);
  return refreshed;
}

export const handlers = [
  http.get('/api/catalog/products', ({ request }) => {
    const url = new URL(request.url);
    const search = url.searchParams.get('search')?.toLowerCase().trim();
    const category = url.searchParams.get('category');
    const result = products.filter(
      (product) =>
        (!category || product.category === category) &&
        (!search ||
          product.name.toLowerCase().includes(search) ||
          product.description.toLowerCase().includes(search)),
    );
    return HttpResponse.json(result);
  }),

  http.get('/api/catalog/products/:productId', ({ params }) => {
    const product = products.find((item) => item.id === params['productId']);
    return product
      ? HttpResponse.json(product)
      : problem(404, 'Product not found', 'This product is no longer available.');
  }),

  http.post('/api/identity/auth/register', async ({ request }) => {
    const payload = (await request.json()) as Partial<RegisterRequest>;
    if (
      typeof payload.name !== 'string' ||
      typeof payload.email !== 'string' ||
      typeof payload.password !== 'string' ||
      !payload.name.trim() ||
      !payload.email.includes('@') ||
      payload.password.length < 8
    ) {
      return problem(
        400,
        'Invalid registration',
        'Enter a name, valid email, and password of at least 8 characters.',
      );
    }

    const users = readState<MockUser[]>(usersKey, [demoUser]);
    if (users.some((user) => user.email.toLowerCase() === payload.email!.toLowerCase())) {
      return problem(409, 'Email already registered', 'Sign in or use a different email address.');
    }

    const user: MockUser = {
      id: crypto.randomUUID(),
      name: payload.name.trim(),
      username: payload.username?.trim(),
      phoneNumber: payload.phoneNumber || null,
      email: payload.email.trim().toLowerCase(),
      password: payload.password,
    };
    users.push(user);
    writeState(usersKey, users);
    return HttpResponse.json(toAuthResponse(user), { status: 201 });
  }),

  http.put('/api/identity/auth/profile/phone', async ({ request }) => {
    const user = authenticatedUser(request);
    if (!user) return problem(401, 'Unauthorized', 'Sign in to update your profile.');
    const { phoneNumber } = (await request.json()) as { phoneNumber: string };
    if (!/^\+[1-9]\d{7,14}$/.test(phoneNumber)) return problem(400, 'Invalid phone', 'Use a number with country code.');
    const users = readState<MockUser[]>(usersKey, [demoUser]);
    const updated = { ...user, phoneNumber };
    writeState(usersKey, users.map((item) => item.id === user.id ? updated : item));
    return HttpResponse.json(toAuthResponse(updated));
  }),

  http.post('/api/identity/auth/login', async ({ request }) => {
    const payload = (await request.json()) as { username?: string; email?: string; password?: string };
    const identifier = (payload.username ?? payload.email ?? '').trim().toLowerCase();
    if (!identifier || typeof payload.password !== 'string') {
      return problem(400, 'Invalid login', 'Email and password are required.');
    }

    const user = readState<MockUser[]>(usersKey, [demoUser]).find(
      (item) =>
        (item.username?.toLowerCase() === identifier || item.email.toLowerCase() === identifier) &&
        item.password === payload.password,
    );
    return user
      ? HttpResponse.json(toAuthResponse(user))
      : problem(401, 'Invalid credentials', 'Check your email and password, then try again.');
  }),

  http.get('/api/orders/shipping-address', ({ request }) => {
    const user = authenticatedUser(request);
    if (!user) return problem(401, 'Unauthorized', 'Sign in to view your address.');
    const latest = refreshedOrders().filter((order) => order.userId === user.id)
      .sort((a, b) => b.createdAt.localeCompare(a.createdAt))[0];
    return latest ? HttpResponse.json(latest.shippingAddress) : new HttpResponse(null, { status: 204 });
  }),

  http.get('/api/orders', ({ request }) => {
    const user = authenticatedUser(request);
    if (!user) {
      return problem(401, 'Unauthorized', 'Sign in to view your orders.');
    }
    return HttpResponse.json(refreshedOrders().filter((order) => order.userId === user.id));
  }),

  http.post('/api/orders', async ({ request }) => {
    const user = authenticatedUser(request);
    if (!user) {
      return problem(401, 'Unauthorized', 'Sign in before placing an order.');
    }

    const payload = (await request.json()) as CreateOrderRequest;
    if (
      !payload ||
      !Array.isArray(payload.items) ||
      payload.items.length === 0 ||
      !payload.shippingAddress?.name ||
      !payload.shippingAddress?.addressLine1 ||
      !payload.shippingAddress?.city ||
      !payload.shippingAddress?.postalCode
    ) {
      return problem(
        400,
        'Invalid order',
        'A shipping address and at least one item are required.',
      );
    }

    const items = payload.items.map((item) => {
      const product = products.find((candidate) => candidate.id === item.productId);
      return product && Number.isInteger(item.quantity) && item.quantity > 0
        ? {
            productId: product.id,
            name: product.name,
            unitPrice: product.price,
            quantity: item.quantity,
            lineTotal: product.price * item.quantity,
            imageUrl: product.imageUrl,
          }
        : null;
    });
    if (items.some((item) => item === null)) {
      return problem(400, 'Invalid order item', 'One or more items are unavailable.');
    }

    const resolvedItems = items.filter((item) => item !== null);
    const order: Order = {
      id: crypto.randomUUID(),
      userId: user.id,
      status: 'Pending',
      items: resolvedItems,
      shippingAddress: payload.shippingAddress,
      total: resolvedItems.reduce((sum, item) => sum + item.lineTotal, 0),
      currency: 'USD',
      createdAt: new Date().toISOString(),
    };

    const orders = readState<Order[]>(ordersKey, []);
    orders.unshift(order);
    writeState(ordersKey, orders);
    return HttpResponse.json(order, { status: 201 });
  }),

  http.get('/api/orders/:orderId', ({ request, params }) => {
    const user = authenticatedUser(request);
    if (!user) {
      return problem(401, 'Unauthorized', 'Sign in to view this order.');
    }

    const order = refreshedOrders().find(
      (item) => item.id === params['orderId'] && item.userId === user.id,
    );
    return order
      ? HttpResponse.json(order)
      : problem(404, 'Order not found', 'This order could not be found.');
  }),
];
