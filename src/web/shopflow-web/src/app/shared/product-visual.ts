const categoryVisuals: Record<string, string> = {
  Accessories: '◷',
  Home: '⌂',
  Outdoors: '↗',
  Tech: '◉',
  Travel: '✳',
};

export function productVisual(category: string): string {
  return categoryVisuals[category] ?? '✦';
}
