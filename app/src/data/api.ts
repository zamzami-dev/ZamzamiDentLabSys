// src/data/api.ts
const API_BASE = 'https://localhost:7000/api';

export async function getCases() {
  const res = await fetch(`${API_BASE}/cases`);
  return res.json();
}