# Online Store

A small online shop. Customers search for products, fill a cart, order and see their past
orders. Admins manage the products.

- **API:** ASP.NET Core on .NET 10, Entity Framework Core, SQL Server
- **Client:** Angular 22 with Angular Material
- **Tests:** xUnit against a real SQL Server, and Vitest for the client

## Run it

### The whole shop, in Docker

1. Copy `.env.example` to `.env`, read the note about SQL Server's licence, and fill in the rest.
2. Run this in the project folder. The first time takes a few minutes.

   ```powershell
   docker compose up --build --detach --wait
   ```

3. Open http://localhost:8080. There are sample products to try it with.

Create an account to shop, or sign in with the admin email and password from `.env` to manage
products. `docker compose down` stops the shop and keeps its data. Adding `--volumes` deletes the
data too. Sign out in the browser as well then, because a sign-in stays valid for up to an hour.

### While working on the code

You need the .NET 10 SDK, Node 24 or newer, and Docker. Fill in `.env` as above, then:

**1. Start only the database.**

```powershell
docker compose up --detach --wait db
```

**2. Give the API its settings.** They are kept outside the project, so they can't end up on
GitHub. Use the values from your `.env` for the parts in capitals:

```powershell
cd api/src/OnlineStore.Api
dotnet user-secrets set "ConnectionStrings:Store" "Server=tcp:127.0.0.1,1433;Database=OnlineStore;User Id=sa;Password=DB_PASSWORD;TrustServerCertificate=True"
dotnet user-secrets set "Jwt:SigningKey" "JWT_SIGNING_KEY"
dotnet user-secrets set "Setup:AdminEmail" "ADMIN_EMAIL"
dotnet user-secrets set "Setup:AdminPassword" "ADMIN_PASSWORD"
```

**3. Start the API.** The first start creates the database, the admin and the sample products.
The API describes itself at http://localhost:5277/swagger.

```powershell
dotnet run
```

**4. Start the client** in a second terminal, from the project folder, and open
http://localhost:4200.

```powershell
cd client
npm ci
npm start
```

## Test it

```powershell
cd api
dotnet test --solution OnlineStore.slnx
```

```powershell
cd client
npm test
```

The API tests start their own SQL Server in Docker, under the same licence, and throw it away
afterwards. GitHub runs all the tests on every push to `main`, and also starts the whole shop in
Docker to see that the parts work together.

## How it works

**Two customers can't buy the last item.** Stock goes down with a single
`UPDATE … WHERE Stock >= quantity`, so the database decides who gets it. The whole order is one
transaction: every line succeeds or none does. Products are taken in id order, so two orders
for the same things can't lock each other out.

**The price you saw is the price you pay.** Prices always come from the database, never from
the browser. The browser sends the total it showed, and the order is refused if that is no
longer right. Totals are added in whole paise, because `10.3 * 3` in JavaScript is
`30.900000000000002`.

**Old orders don't change.** Each order line has its own copy of the product's name and price.

**Admins can't overwrite each other.** Saving a product sends back the version that was opened.
If someone saved in between, the second save is refused.

**The API doesn't trust the client.** Signing up always creates a customer. The role is checked
on every request, whatever the browser shows. Passwords are stored as hashes, and signing in
gives the same message for an unknown email and a wrong password.

**The search lives in the address bar,** so Back, refresh and shared links work. The cart keeps
only product ids and quantities; names, prices and stock are loaded fresh.

**The browser talks to one address.** nginx sends the client's files and passes anything under
`/api` on to the API. It also tells browsers to run only the shop's own scripts.

**The API tests use a real SQL Server,** because the rules above depend on how it locks rows and
checks constraints. An in-memory stand-in would pass without proving them.

## Not included

- Online payment. Orders are paid for on delivery.
- Delivery status, and a list of all orders for admins.
- Emails and password reset.
- A limit on sign-in attempts, and protection against the same order being sent again after a
  lost connection.
- The sign-in token is kept in `localStorage`. That is simple and survives a refresh, but a
  script injected into the page could read it. Allowing only the shop's own scripts makes that
  harder. A real shop should use an HttpOnly cookie.
- Locally, the API signs in to SQL Server as `sa`. A real one needs its own login with fewer
  rights.

## Credit

This grew out of two projects by [Anand-wase](https://github.com/Anand-wase):
[OnlineShopping](https://github.com/Anand-wase/OnlineShopping), the first version of the API, and
[AngularShoppingCart](https://github.com/Anand-wase/AngularShoppingCart), the first version of the
client. The first two commits bring them in, and say what was left out.
