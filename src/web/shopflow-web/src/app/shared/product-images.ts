const localProductIds = new Set([
  'studio-headphones',
  'pour-over-set',
  'weekender-duffel',
  'everyday-watch',
  'linen-throw',
  'desk-lamp',
  'trail-bottle',
  'canvas-crossbody',
]);

export function productImage(product: { id: string; imageUrl: string | null }): string | null {
  return localProductIds.has(product.id)
    ? `/assets/products/${product.id}.webp`
    : product.imageUrl || null;
}
