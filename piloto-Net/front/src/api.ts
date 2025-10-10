const API_BASE = 'https://localhost:5000';

export async function post(path: string, body: any, headers: Record<string, string> = {}) {
  const res = await fetch(`${API_BASE}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json', ...headers },
    body: JSON.stringify(body),
  });
  return res;
}

export async function get(path: string, headers: Record<string, string> = {}) {
  const res = await fetch(`${API_BASE}${path}`, {
    method: 'GET',
    headers: { 'Content-Type': 'application/json', ...headers },
  });
  return res;
}
