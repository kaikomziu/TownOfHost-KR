// Supabase の関数を呼ぶ(公開してよいキー。表には直接さわれない)
const TOH_API = 'https://dopygmihkhdqeybmleao.supabase.co/rest/v1/rpc/';
const TOH_KEY = 'sb_publishable_5JfYsgahF7KMePmShtOk7g_GZ7jtCVe';
async function tohRpc(name, body = {}) {
  const res = await fetch(TOH_API + name, { method: 'POST', headers: { apikey: TOH_KEY, 'Content-Type': 'application/json' }, body: JSON.stringify(body) });
  const text = await res.text();
  const data = text ? JSON.parse(text) : null;
  if (!res.ok) throw new Error(data?.code === 'P0001' ? data.message : '通信に失敗しました(' + res.status + ')');
  return data;
}
