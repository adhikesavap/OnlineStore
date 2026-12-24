import {
  HttpTestingController,
  provideHttpClientTesting,
  TestRequest,
} from '@angular/common/http/testing';
import { MATERIAL_ANIMATIONS } from '@angular/material/core';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { App } from '../app';
import { appConfig } from '../app.config';
import { Page, Product } from '../products/product';

// Opening the first page can take a few seconds on a slow machine, and that is not a failure.
// The limit is only here to stop a test that hangs.
vi.setConfig({ testTimeout: 30_000 });

/**
 * Opens the real app at an address: its own routes, guards and interceptor, header included.
 * Only the API is played by the test, so what is checked here is what a customer would get.
 */
export async function openApp(url: string): Promise<AppTester> {
  TestBed.configureTestingModule({
    providers: [
      ...appConfig.providers,
      provideHttpClientTesting(),
      { provide: MATERIAL_ANIMATIONS, useValue: { animationsDisabled: true } },
    ],
  });
  const app = new AppTester();
  await app.goTo(url);
  return app;
}

export class AppTester {
  private readonly api = TestBed.inject(HttpTestingController);
  private readonly router = TestBed.inject(Router);
  private readonly page = TestBed.createComponent(App);

  get address(): string {
    return this.router.url;
  }

  /** What is on screen, windows and messages on top of the page included. */
  get text(): string {
    return this.screen.textContent!.replace(/\s+/g, ' ');
  }

  private get screen(): HTMLElement {
    return this.page.nativeElement.ownerDocument.body;
  }

  async goTo(url: string): Promise<void> {
    await this.router.navigateByUrl(url);
    await this.settle();
  }

  /** The one request waiting for this address. Fails if there is none, or more than one. */
  request(method: string, path: string): TestRequest {
    return this.api.expectOne((r) => r.method === method && r.url === path, `${method} ${path}`);
  }

  async answer(method: string, path: string, body: object | null): Promise<TestRequest> {
    const request = this.request(method, path);
    request.flush(body);
    await this.settle();
    return request;
  }

  async refuse(method: string, path: string, status: number, detail?: string): Promise<void> {
    this.request(method, path).flush(detail ? { detail } : null, { status, statusText: 'Refused' });
    await this.settle();
  }

  /** Fails if the app asked the API for anything the test hasn't answered. */
  expectNothingMoreAsked(): void {
    this.api.verify();
  }

  button(name: string): HTMLButtonElement {
    return this.oneOf('button, a', name, (e) => e.getAttribute('aria-label') ?? e.textContent!);
  }

  async click(name: string): Promise<void> {
    this.button(name).click();
    await this.settle();
  }

  async type(label: string, value: string): Promise<void> {
    const field = this.field(label);
    field.value = value;
    field.dispatchEvent(new Event('input'));
    await this.settle();
  }

  /** Picks an option from a dropdown, like the category of a product. */
  async choose(label: string, option: string): Promise<void> {
    const field = this.oneOf('mat-form-field:has(mat-select)', label, (e) => e.textContent!);
    field.querySelector<HTMLElement>('mat-select')!.click();
    await this.settle();
    this.oneOf('mat-option', option, (e) => e.textContent!).click();
    await this.settle();
  }

  fieldValue(label: string): string {
    return this.field(label).value;
  }

  /** Sends the form on screen, as its button or the Enter key would. */
  async submit(): Promise<void> {
    this.screen.querySelector('form')!.requestSubmit();
    await this.settle();
  }

  /** Lets navigation, pages that load on demand and drawing finish. */
  async settle(): Promise<void> {
    for (let i = 0; i < 3; i++) {
      do {
        await new Promise((resolve) => setTimeout(resolve));
      } while (this.router.currentNavigation());
      TestBed.tick();
    }
  }

  private field(label: string): HTMLInputElement {
    const { htmlFor } = this.oneOf<HTMLLabelElement>('label', label, (e) => e.textContent!);
    return this.screen.querySelector<HTMLInputElement>(`#${htmlFor}`)!;
  }

  private oneOf<T extends HTMLElement>(
    selector: string,
    name: string,
    nameOf: (element: T) => string,
  ): T {
    const all = Array.from(this.screen.querySelectorAll<T>(selector));
    const exact = all.filter((element) => nameOf(element).trim() === name);
    const found = exact.length ? exact : all.filter((element) => nameOf(element).includes(name));
    if (found.length !== 1) {
      const names = all.map((element) => nameOf(element).trim()).join(' | ');
      throw new Error(`Expected one "${name}", found ${found.length}. On screen: ${names}`);
    }
    return found[0];
  }
}

export function signInAs(role: 'Admin' | 'Customer', minutesLeft = 60): void {
  localStorage.setItem(
    'session',
    JSON.stringify({
      token: 'a-token',
      expiresAtUtc: new Date(Date.now() + minutesLeft * 60_000).toISOString(),
      user: { id: 7, name: 'Asha', email: 'asha@example.com', role },
    }),
  );
}

export function fillCart(...items: [productId: number, quantity: number][]): void {
  localStorage.setItem(
    'cart',
    JSON.stringify(items.map(([productId, quantity]) => ({ productId, quantity }))),
  );
}

export function product(changes: Partial<Product> = {}): Product {
  return {
    id: 1,
    name: 'Chilli Powder',
    description: null,
    price: 10.3,
    stock: 50,
    imageUrl: null,
    categoryId: 4,
    categoryName: 'Groceries',
    version: 'AAAAAAAAB9E=',
    ...changes,
  };
}

export function pageOf<T>(items: T[], changes: Partial<Page<T>> = {}): Page<T> {
  return { items, total: items.length, page: 1, pageSize: 12, ...changes };
}
