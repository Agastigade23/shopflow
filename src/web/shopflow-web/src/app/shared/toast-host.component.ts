import { Component, inject } from '@angular/core';
import { ToastService } from './toast.service';

@Component({
  selector: 'app-toast-host',
  template: `
    @if (toast.message(); as message) {
      <div class="toast" role="alert">
        <span>{{ message }}</span>
        <button type="button" aria-label="Dismiss notification" (click)="toast.dismiss()">×</button>
      </div>
    }
  `,
  styles: `
    .toast {
      position: fixed;
      z-index: 20;
      right: 24px;
      bottom: 24px;
      display: flex;
      align-items: center;
      gap: 18px;
      max-width: min(420px, calc(100vw - 32px));
      padding: 14px 16px;
      border: 1px solid #e8d4cd;
      border-radius: 8px;
      background: #fff8f5;
      box-shadow: 0 12px 32px rgba(32, 35, 31, 0.14);
      color: #6a3d30;
      font-size: 13px;
    }

    button {
      border: 0;
      background: none;
      color: inherit;
      cursor: pointer;
      font-size: 20px;
    }
  `,
})
export class ToastHostComponent {
  protected readonly toast = inject(ToastService);
}
