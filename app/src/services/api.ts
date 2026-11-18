import axios from 'axios';

// إنشاء نسخة مخصصة من Axios تعتمد على الرابط الموجود في ملف .env
const api = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL,
    headers: {
        'Content-Type': 'application/json',
    },
});

// (اختياري متقدم): إضافة Interceptor لإرسال التوكن تلقائياً مع كل طلب إن وجد
api.interceptors.request.use(
    (config) => {
        //const token = localStorage.getItem('token'); // مثال لجلب توكن المصادقة
        const token='eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJodHRwOi8vc2NoZW1hcy54bWxzb2FwLm9yZy93cy8yMDA1LzA1L2lkZW50aXR5L2NsYWltcy9uYW1laWRlbnRpZmllciI6IjEwIiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvbmFtZSI6ImFkbWluIiwiaHR0cDovL3NjaGVtYXMueG1sc29hcC5vcmcvd3MvMjAwNS8wNS9pZGVudGl0eS9jbGFpbXMvZW1haWxhZGRyZXNzIjoiQWRtaW5AZ21haWwuY29tIiwiaHR0cDovL3NjaGVtYXMubWljcm9zb2Z0LmNvbS93cy8yMDA4LzA2L2lkZW50aXR5L2NsYWltcy9yb2xlIjoiU3lzQWRtaW4iLCJMYWJJZCI6IjMiLCJGdWxsTmFtZSI6ImFkbWluIiwianRpIjoiNjE4ZWEyZTMtYjgyZC00YWRjLWFiZjItYzE4ZjJjY2NjMzA5IiwiZXhwIjoxNzk0NTQ2MDA0LCJpc3MiOiJEZW50YWxMYWJTYUFTIiwiYXVkIjoiRGVudGFsTGFiU2FBUy1Vc2VycyJ9.144ABTko18tIUwyPd8az3jCLagK7ddylZgdsytnffFM';
        if (token) {
            config.headers.Authorization = `Bearer ${token}`;
        }
        return config;
    },
    (error) => {
        return Promise.reject(error);
    }
);

export default api;