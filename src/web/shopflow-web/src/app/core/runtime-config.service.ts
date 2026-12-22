import { Injectable } from '@angular/core';

export interface RuntimeConfig {
  apiBaseUrl: string;
  catalogApiBaseUrl?: string;
  identityApiBaseUrl?: string;
  enableMocks: boolean;
}

function isRuntimeConfig(value: unknown): value is RuntimeConfig {
  if (typeof value !== 'object' || value === null) {
    return false;
  }

  const config = value as Record<string, unknown>;
  return (
    typeof config['apiBaseUrl'] === 'string' &&
    typeof config['enableMocks'] === 'boolean' &&
    (config['catalogApiBaseUrl'] === undefined ||
      typeof config['catalogApiBaseUrl'] === 'string') &&
    (config['identityApiBaseUrl'] === undefined ||
      typeof config['identityApiBaseUrl'] === 'string')
  );
}

@Injectable({ providedIn: 'root' })
export class RuntimeConfigService {
  private loadedConfig: RuntimeConfig | null = null;

  get settings(): RuntimeConfig {
    if (!this.loadedConfig) {
      throw new Error('Runtime configuration has not been loaded.');
    }

    return this.loadedConfig;
  }

  async load(): Promise<void> {
    const response = await fetch('/assets/config.json', { cache: 'no-store' });
    if (!response.ok) {
      throw new Error(`Could not load runtime configuration (${response.status}).`);
    }

    const config: unknown = await response.json();
    if (!isRuntimeConfig(config) || !config.apiBaseUrl.trim()) {
      throw new Error('Runtime configuration is invalid.');
    }

    this.loadedConfig = config;
  }

  url(path: string): string {
    return this.buildUrl(this.settings.apiBaseUrl, path);
  }

  identityUrl(path: string): string {
    return this.buildUrl(this.settings.identityApiBaseUrl || this.settings.apiBaseUrl, path);
  }

  catalogUrl(path: string): string {
    return this.buildUrl(this.settings.catalogApiBaseUrl || this.settings.apiBaseUrl, path);
  }

  private buildUrl(base: string, path: string): string {
    const baseUrl = base.replace(/\/+$/, '');
    const relativePath = path.replace(/^\/+/, '');
    return `${baseUrl}/${relativePath}`;
  }
}
