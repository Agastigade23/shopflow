import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthSession } from './core/auth-session.service';
import { CartStore } from './features/cart/cart.store';
import { ToastHostComponent } from './shared/toast-host.component';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, ToastHostComponent],
  selector: 'app-root',
  styleUrl: './app.scss',
  templateUrl: './app.html',
})
export class App {
  protected readonly session = inject(AuthSession);
  protected readonly cart = inject(CartStore);
  private readonly router = inject(Router);
  protected readonly accountMenuOpen = signal(false);

  protected toggleAccountMenu(): void {
    this.accountMenuOpen.update((isOpen) => !isOpen);
  }

  protected closeAccountMenu(): void {
    this.accountMenuOpen.set(false);
  }

  protected signOut(): void {
    this.accountMenuOpen.set(false);
    this.session.clear();
    void this.router.navigateByUrl('/products');
  }
}
