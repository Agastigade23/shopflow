export interface Product {
  id: string;
  name: string;
  description: string;
  category: string;
  price: number;
  currency: string;
  imageUrl: string | null;
  inStock: number;
}

export interface AuthUser {
  username?: string;
  phoneNumber?: string | null;
  id: string;
  name: string;
  email: string;
}

export interface LoginRequest {
  username: string;
  password: string;
}

export interface RegisterRequest extends LoginRequest {
  name: string;
  email?: string;
  phoneNumber?: string | null;
}

export interface UpdateProfileRequest {
  name: string;
  username: string;
  email: string;
  phoneNumber?: string | null;
}

export interface AuthResponse {
  user: AuthUser;
  accessToken: string;
  tokenType: 'Bearer';
  refreshToken?: string;
  expiresIn?: number;
  refreshTokenExpiresAt?: string;
}

export interface UserProfileResponse {
  id: string;
  name: string;
  email: string;
  username: string;
  phoneNumber?: string | null;
}

export interface ShippingAddress {
  name: string;
  addressLine1: string;
  addressLine2?: string;
  city: string;
  region: string;
  postalCode: string;
  country: string;
}

export interface CreateOrderRequest {
  items: Array<{ productId: string; quantity: number }>;
  shippingAddress: ShippingAddress;
}

export type OrderStatus = 'Pending' | 'Processing' | 'Completed' | 'Failed';

export interface OrderItem {
  productId: string;
  name: string;
  unitPrice: number;
  quantity: number;
  lineTotal: number;
  imageUrl: string | null;
}

export interface Order {
  id: string;
  userId: string;
  status: OrderStatus;
  items: OrderItem[];
  shippingAddress: ShippingAddress;
  total: number;
  currency: string;
  createdAt: string;
}
