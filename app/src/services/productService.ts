import api from './api';
import type { Product } from '../types/index';

// جلب كل المنتجات (GET)
export const getProducts = async (): Promise<Product[]> => {
    const response = await api.get<Product[]>('/Products'); // يتطابق مع اسم الكنترولر في .NET
    return response.data;
};

// إضافة منتج جديد (POST)
export const createProduct = async (productData: Omit<Product, 'id'>): Promise<Product> => {
    const response = await api.post<Product>('/Products', productData);
    return response.data;
};