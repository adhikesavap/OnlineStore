import { AppTester, openApp, pageOf, product } from '../testing/open-app';

const categories = [
  { id: 3, name: 'Footwear' },
  { id: 4, name: 'Groceries' },
];

async function openShop(url: string, results = pageOf([product()])): Promise<AppTester> {
  const app = await openApp(url);
  await app.answer('GET', '/api/categories', categories);
  await app.answer('GET', '/api/products', results);
  return app;
}

function askedFor(app: AppTester): Record<string, string | null> {
  const { params } = app.request('GET', '/api/products').request;
  return Object.fromEntries(params.keys().map((key) => [key, params.get(key)]));
}

const longerThanAPauseInTyping = () => new Promise((resolve) => setTimeout(resolve, 350));

describe('Shop page', () => {
  beforeEach(() => localStorage.clear());

  it('searches for what the address bar says', async () => {
    const app = await openApp('/products?search=shoe&category=3&sort=PriceLowToHigh&page=2');
    expect(askedFor(app)).toEqual({
      search: 'shoe',
      categoryId: '3',
      sort: 'PriceLowToHigh',
      page: '2',
    });
    expect(app.fieldValue('Search products')).toBe('shoe');
  });

  it('puts a search in the address bar and starts again at page 1', async () => {
    const app = await openShop('/products?category=3&page=2');
    await app.type('Search products', ' shoe ');
    await longerThanAPauseInTyping();
    await app.settle();
    expect(app.address).toBe('/products?category=3&search=shoe');
    expect(askedFor(app)).toEqual({ search: 'shoe', categoryId: '3', sort: 'Name', page: '1' });
  });

  it('waits for a pause in typing instead of asking about every letter', async () => {
    const app = await openShop('/products');
    for (const text of ['s', 'sh', 'sho', 'shoe']) {
      await app.type('Search products', text);
    }
    app.expectNothingMoreAsked();
    await longerThanAPauseInTyping();
    await app.settle();
    expect(askedFor(app)['search']).toBe('shoe'); // fails if there is more than one request
  });

  it('starts again at page 1 when the category changes, and keeps the search', async () => {
    const app = await openShop('/products?search=shoe&page=2');
    await app.click('Footwear');
    expect(app.address).toBe('/products?search=shoe&category=3');
  });

  it('sorts', async () => {
    const app = await openShop('/products?page=2');
    await app.choose('Sort by', 'Price, high to low');
    expect(app.address).toBe('/products?sort=PriceHighToLow');
  });

  it('moves to the next page and keeps this one on screen until it arrives', async () => {
    const app = await openShop('/products', pageOf([product()], { total: 14 }));
    await app.click('Next page');
    expect(app.address).toBe('/products?page=2');
    expect(app.text).toContain('Chilli Powder');

    const shoes = product({ id: 2, name: 'Running Shoes' });
    await app.answer('GET', '/api/products', pageOf([shoes], { total: 14, page: 2 }));
    expect(app.text).toContain('Running Shoes');
    expect(app.text).not.toContain('Chilli Powder');
  });

  it('offers a way out when nothing matches', async () => {
    const app = await openShop('/products?search=zebra&category=3', pageOf([]));
    expect(app.text).toContain('Nothing matches');
    await app.click('Show everything');
    expect(app.address).toBe('/products');
    expect(app.fieldValue('Search products')).toBe('');
  });

  it('offers another try when the API is down', async () => {
    const app = await openApp('/products');
    await app.answer('GET', '/api/categories', categories);
    await app.refuse('GET', '/api/products', 503);
    expect(app.text).toContain("We couldn't load the products.");

    await app.click('Try again');
    await app.answer('GET', '/api/products', pageOf([product()]));
    expect(app.text).toContain('Chilli Powder');
  });

  it('never lets more into the cart than there is in stock', async () => {
    const app = await openShop('/products', pageOf([product({ stock: 2 })]));
    expect(app.text).toContain('Only 2 left');
    await app.click('Add Chilli Powder to cart');
    await app.click('Add Chilli Powder to cart');
    expect(app.button('Add Chilli Powder to cart').disabled).toBe(true);
    expect(app.button('Cart, 2 items')).toBeTruthy();
  });

  it('has no button for something that is sold out', async () => {
    const app = await openShop('/products', pageOf([product({ stock: 0 })]));
    expect(app.text).toContain('Sold out');
    expect(() => app.button('Add Chilli Powder to cart')).toThrow();
  });
});
