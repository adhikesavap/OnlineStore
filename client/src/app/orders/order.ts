/** These mirror the API's DTOs. */
export interface Order {
  id: number;
  placedAt: string;
  deliveryAddress: string;
  phone: string;
  total: number;
  lines: OrderLine[];
}

export interface OrderLine {
  productId: number | null;
  productName: string;
  unitPrice: number;
  quantity: number;
}

export interface PlaceOrder {
  deliveryAddress: string;
  phone: string;
  lines: { productId: number; quantity: number }[];
  expectedTotal: number;
}
