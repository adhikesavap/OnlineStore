import { AppTester, fillCart, openApp, pageOf, product, signInAs } from '../testing/open-app';

const chilli = product({ id: 1, name: 'Chilli Powder', price: 10.3, stock: 50 });
const shoes = product({ id: 2, name: 'Running Shoes', price: 2999, stock: 2 });

async function openCart(): Promise<AppTester> {
  const app = await openApp('/cart');
  await app.answer('GET', '/api/products', pageOf([chilli, shoes]));
  return app;
}

async function fillInAddress(app: AppTester): Promise<void> {
  await app.type('Delivery address', '12 Lake Road, Hyderabad');
  await app.type('Phone', '+91 90000 00000');
}

describe('Cart page', () => {
  beforeEach(() => localStorage.clear());

  it('adds up current prices from the API', async () => {
    fillCart([1, 3], [2, 1]);
    const app = await openCart();
    expect(app.text).toContain('Total₹3,029.90');
  });

  it('asks for exactly the products in the cart', async () => {
    fillCart([1, 3], [2, 1]);
    const app = await openApp('/cart');
    const { params } = app.request('GET', '/api/products').request;
    expect(params.getAll('ids')).toEqual(['1', '2']);
  });

  it('does not ask again when only a quantity changes', async () => {
    fillCart([1, 3]);
    const app = await openCart();
    await app.click('One more Chilli Powder');
    expect(app.text).toContain('Total₹41.20');
    app.expectNothingMoreAsked();
  });

  it('asks visitors to sign in, and comes back here afterwards', async () => {
    fillCart([1, 1]);
    const app = await openCart();
    await app.click('Sign in to order');
    expect(app.address).toBe('/login?returnUrl=%2Fcart');
    expect(app.button('Cart, 1 items')).toBeTruthy();
  });

  it('holds back an order for more than is left', async () => {
    signInAs('Customer');
    fillCart([2, 3]);
    const app = await openCart();
    expect(app.text).toContain('Only 2 left');
    expect(app.button('Place order').disabled).toBe(true);

    await app.click('One less Running Shoes');
    expect(app.button('Place order').disabled).toBe(false);
    expect(app.button('One more Running Shoes').disabled).toBe(true);
  });

  it('holds back an order with a product that is gone', async () => {
    signInAs('Customer');
    fillCart([1, 1], [99, 1]);
    const app = await openCart();
    expect(app.text).toContain('No longer sold');
    expect(app.button('Place order').disabled).toBe(true);

    await app.click('Remove');
    await app.answer('GET', '/api/products', pageOf([chilli]));
    expect(app.button('Place order').disabled).toBe(false);
  });

  it('places the order, empties the cart and shows it', async () => {
    signInAs('Customer');
    fillCart([1, 3]);
    const app = await openCart();
    await fillInAddress(app);
    await app.click('Place order');

    const placed = await app.answer('POST', '/api/orders', { id: 41 });
    expect(placed.request.body).toEqual({
      deliveryAddress: '12 Lake Road, Hyderabad',
      phone: '+91 90000 00000',
      lines: [{ productId: 1, quantity: 3 }],
      expectedTotal: 30.9,
    });
    expect(app.address).toBe('/orders?placed=41');
    expect(app.button('Cart, 0 items')).toBeTruthy();
  });

  it('sends one order when the button is pressed twice', async () => {
    signInAs('Customer');
    fillCart([1, 1]);
    const app = await openCart();
    await fillInAddress(app);
    const button = app.button('Place order');
    button.click();
    button.click();
    app.request('POST', '/api/orders'); // fails if there are two
  });

  it('shows the new price when it changed, and orders at that one', async () => {
    signInAs('Customer');
    fillCart([1, 2]);
    const app = await openCart();
    await fillInAddress(app);
    await app.click('Place order');
    await app.refuse('POST', '/api/orders', 409, 'A price has changed.');
    await app.answer('GET', '/api/products', pageOf([{ ...chilli, price: 12 }]));
    expect(app.text).toContain('A price has changed.');
    expect(app.text).toContain('Total₹24.00');

    await app.click('Place order');
    expect(app.request('POST', '/api/orders').request.body.expectedTotal).toBe(24);
  });

  it('keeps the cart when the order fails', async () => {
    signInAs('Customer');
    fillCart([1, 2]);
    const app = await openCart();
    await fillInAddress(app);
    await app.click('Place order');
    await app.refuse('POST', '/api/orders', 500);
    expect(app.text).toContain('Something went wrong');
    expect(app.button('Cart, 2 items')).toBeTruthy();
    expect(app.button('Place order').disabled).toBe(false);
  });

  it('does not send an order without an address', async () => {
    signInAs('Customer');
    fillCart([1, 1]);
    const app = await openCart();
    await app.click('Place order');
    expect(app.text).toContain('Enter the full address');
    app.expectNothingMoreAsked();
  });
});
