import { AppTester, openApp, pageOf, product, signInAs } from '../testing/open-app';

const categories = [
  { id: 3, name: 'Footwear' },
  { id: 4, name: 'Groceries' },
];
const chilli = product({ id: 5, version: 'the-version-that-was-opened' });

async function openAdmin(url = '/manage-products', results = pageOf([chilli])): Promise<AppTester> {
  signInAs('Admin');
  const app = await openApp(url);
  await app.answer('GET', '/api/products', results);
  return app;
}

async function openForm(button: string): Promise<AppTester> {
  const app = await openAdmin();
  await app.click(button);
  await app.answer('GET', '/api/categories', categories);
  return app;
}

describe('Manage products', () => {
  beforeEach(() => localStorage.clear());

  it('sends back the version it opened, so the API can spot a clash', async () => {
    const app = await openForm('Edit Chilli Powder');
    await app.type('Price', '12.50');
    await app.submit();

    const saved = await app.answer('PUT', '/api/products/5', { ...chilli, price: 12.5 });
    expect(saved.request.body).toEqual({
      name: 'Chilli Powder',
      description: '',
      categoryId: 4,
      price: 12.5,
      stock: 50,
      imageUrl: null,
      version: 'the-version-that-was-opened',
    });
    await app.answer('GET', '/api/products', pageOf([{ ...chilli, price: 12.5 }]));
    expect(app.text).toContain('Chilli Powder is saved.');
    expect(app.text).toContain('₹12.50');
  });

  it('keeps what was typed when a save is refused, then loads what the other admin saved', async () => {
    const app = await openForm('Edit Chilli Powder');
    await app.type('Price', '12.50');
    await app.submit();
    await app.refuse('PUT', '/api/products/5', 409, 'Someone else changed this.');
    expect(app.text).toContain('Someone else changed this.');
    expect(app.fieldValue('Price')).toBe('12.50');

    await app.click('Cancel');
    await app.answer('GET', '/api/products', pageOf([{ ...chilli, price: 9, version: 'newer' }]));
    await app.click('Edit Chilli Powder');
    expect(app.fieldValue('Price')).toBe('9');
  });

  it('adds a product', async () => {
    const app = await openForm('Add product');
    await app.type('Name', 'Rain Boots');
    await app.choose('Category', 'Footwear');
    await app.type('Price', '1299');
    await app.type('In stock', '0');
    await app.submit();

    const { body } = app.request('POST', '/api/products').request;
    expect(body).toMatchObject({ name: 'Rain Boots', categoryId: 3, price: 1299, stock: 0 });
    expect(body.version).toBeUndefined();
  });

  it('checks the form before sending it', async () => {
    const app = await openForm('Add product');
    await app.type('Price', '-1');
    await app.type('In stock', '1.5');
    await app.submit();
    expect(app.text).toContain('Enter a name');
    expect(app.text).toContain('Pick a category.');
    expect(app.text).toContain('Enter a price above zero.');
    expect(app.text).toContain('Enter a whole number');
    app.expectNothingMoreAsked();
  });

  it('asks before deleting', async () => {
    const app = await openAdmin();
    await app.click('Delete Chilli Powder');
    expect(app.text).toContain('Delete Chilli Powder?');
    await app.click('Cancel');
    app.expectNothingMoreAsked();

    await app.click('Delete Chilli Powder');
    await app.click('Delete');
    await app.answer('DELETE', '/api/products/5', null);
    await app.answer('GET', '/api/products', pageOf([]));
    expect(app.text).toContain('Chilli Powder is deleted.');
    expect(app.text).toContain('No product matches');
  });

  it('goes back a page after deleting the only product on the last one', async () => {
    const lastPage = pageOf([chilli], { total: 13, page: 2 });
    const app = await openAdmin('/manage-products?page=2', lastPage);
    await app.click('Delete Chilli Powder');
    await app.click('Delete');
    await app.answer('DELETE', '/api/products/5', null);
    expect(app.address).toBe('/manage-products?page=1');
  });
});
