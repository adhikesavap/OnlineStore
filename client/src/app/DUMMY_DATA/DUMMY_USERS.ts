import { User } from "../login/user.model";

export const DUMMY_USERS: User[] = [
  {
    id: '1',
    username: 'Admin',
    email: 'admin@example.com',
    password: 'admin123',
    role: 'admin',
  },
  {
    id: '2',
    username: 'Shopper',
    email: 'shopper@example.com',
    password: 'shopper123',
    role: 'user',
  },
];
