import api from './api';
import type { Case } from '../types/index';

// جلب كل الحالات (GET)
export const getCases = async (): Promise<Case[]> => {
    const response = await api.get<Case[]>('/Cases'); // يتطابق مع اسم الكنترولر في .NET
    return response.data;
};

// إضافة حالة جديدة (POST)
export const createCase = async (caseData: Omit<Case, 'id'>): Promise<Case> => {
    const response = await api.post<Case>('/Cases', caseData);
    return response.data;
};