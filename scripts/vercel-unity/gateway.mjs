const upstream = 'https://lobo-gam-1506803969.netlify.app';
const routes = new Set(['gm/intro','gm/twist','gm/finale','gm/unseal','gm/interrogate-check','gm/solo-verify','tts','archive','health','gm/catalog']);
export default async function handler(req,res) {
  res.setHeader('Cache-Control','private, no-store');
  const route = req.query.route;
  if (!routes.has(route)) return res.status(404).end();
  const read = req.method === 'GET';
  if (!(read || req.method === 'POST' || (route === 'archive' && req.method === 'DELETE'))) return res.status(405).end();
  const origin = req.headers.origin;
  if (req.headers['sec-fetch-site'] === 'cross-site' || (origin && origin !== 'https://' + req.headers.host))
    return res.status(403).json({error:'Żądanie spoza adresu gry.'});
  const headers = {origin:upstream};
  if (req.headers.authorization) headers.authorization = req.headers.authorization;
  let body;
  if (!read) {
    if (req.headers['content-type']?.split(';')[0].trim() !== 'application/json') return res.status(415).end();
    headers['content-type'] = 'application/json';
    body = JSON.stringify(req.body ?? {});
    if (Buffer.byteLength(body) > 65536) return res.status(413).end();
  }
  const query = route === 'archive' && req.query.scope === 'leaderboard' ? '?scope=leaderboard' : '';
  try {
    const reply = await fetch(upstream+'/api/'+route+query, {
      method:req.method, headers, body, redirect:'error', signal:AbortSignal.timeout(55000)
    });
    if (route === 'gm/catalog' && reply.status === 404) return res.status(200).json({cases:[]});
    const type = reply.headers.get('content-type') || '';
    if (type.includes('text/html')) return res.status(502).json({error:'Serwer gry nie udostępnia tej funkcji.'});
    res.setHeader('Content-Type',type || 'application/octet-stream');
    res.status(reply.status).end(Buffer.from(await reply.arrayBuffer()));
  } catch {
    res.status(502).json({error:'Połączenie z centralą nie powiodło się. Spróbuj ponownie.'});
  }
}
