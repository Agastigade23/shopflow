const productImages: Record<string, string> = {
  'studio-headphones':
    'https://images.unsplash.com/photo-1505740420928-5e560c06d30e?auto=format&fit=crop&w=900&q=85',
  'pour-over-set':
    'https://images.unsplash.com/photo-1495474472287-4d71bcdd2085?auto=format&fit=crop&w=900&q=85',
  'weekender-duffel':
    'https://images.unsplash.com/photo-1553062407-98eeb64c6a62?auto=format&fit=crop&w=900&q=85',
  'everyday-watch':
    'https://images.unsplash.com/photo-1523275335684-37898b6baf30?auto=format&fit=crop&w=900&q=85',
  'linen-throw':
    'https://images.unsplash.com/photo-1583845112203-29329902332e?auto=format&fit=crop&w=900&q=85',
  'desk-lamp':
    'https://images.unsplash.com/photo-1507473885765-e6ed057f782c?auto=format&fit=crop&w=900&q=85',
  'trail-bottle':
    'https://images.unsplash.com/photo-1602143407151-7111542de6e8?auto=format&fit=crop&w=900&q=85',
  'canvas-crossbody':
    'https://images.unsplash.com/photo-1548036328-c9fa89d128fa?auto=format&fit=crop&w=900&q=85',
};

export function productImage(product: { id: string; imageUrl: string | null }): string | null {
  return product.imageUrl || productImages[product.id] || null;
}
