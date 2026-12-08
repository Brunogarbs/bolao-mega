# Bolão Mega — front

Next.js (PWA, mobile first) que conversa com a Api em `src/Bolao.Api` por um proxy próprio (`/api/*`).

```powershell
copy .env.example .env.local   # API_URL=http://localhost:5131
npm install
npm run dev                    # http://localhost:3000
npm test
```

Convenções e arquitetura: veja a seção "Front (web/)" do [CLAUDE.md](../CLAUDE.md) na raiz.
