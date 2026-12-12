# Deploy e operação (produção: wo-retsys.tech)

> ⚠️ **Todo push na branch `main` vai para produção automaticamente.**

## Como o deploy acontece

`.github/workflows/deploy.yml` roda num **runner self-hosted na própria VPS** (Hostinger) a cada push na `main`:

1. `cd /root/RETSYS-New && git pull origin main`
2. Regrava o `.env` com os secrets do GitHub (Spotify)
3. `docker compose up -d --build` (rebuild da imagem da aplicação) e `docker image prune -f`
4. Copia `nginx/wo-retsys.tech` para `/etc/nginx/sites-available`, `nginx -t` e `systemctl reload nginx`

Ao subir, o container aplica as **migrations pendentes** e roda o seeder antes de aceitar requisições.

## Segredos (GitHub → Settings → Secrets → Actions)

| Secret | Uso |
|---|---|
| `SPOTIFY_CLIENT_ID`, `SPOTIFY_CLIENT_SECRET` | Player Spotify |
| `MERCADOPAGO_CLIENT_ID`, `MERCADOPAGO_CLIENT_SECRET`, `MERCADOPAGO_WEBHOOK_SECRET` | Pagamentos (ver `docs/pagamentos.md`) |

O workflow grava o `.env` da VPS e o `docker-compose.yml` repassa esse arquivo ao container (`env_file`).

## Containers (`docker-compose.yml`)

| Serviço | Imagem | Porta (somente 127.0.0.1) |
|---|---|---|
| `retsys_db` | postgres:16-alpine (volume `postgres_data`) | 5432 |
| `ollama` | ollama/ollama (volume `ollama_data`) | 11434 |
| `retsys_app` | build de `RETSYS.Web/Dockerfile` (Node 20 → .NET SDK 10 → aspnet 10 + Tesseract); volume `retsys_uploads` em `/app/wwwroot/uploads` | 5000→8080 |

O Nginx é o único exposto (80→301, 443 TLS) e faz proxy para `127.0.0.1:5000`, aceitando envios de até 12 MB
(`client_max_body_size`; o padrão de 1 MB barrava fotos de celular). Firewall: 22, 80, 443.

## Checklist antes de dar push na main

- [ ] `dotnet build RETSYS.slnx` sem erros
- [ ] `dotnet test RETSYS.Tests/RETSYS.Tests.csproj` verde
- [ ] `cd RETSYS.Web && npm run build` sem erros (inclui o verificador do guia visual)
- [ ] Migration nova é **aditiva** (sem DROP de coluna com dados) e foi testada contra uma cópia do banco
- [ ] Nada de segredo novo em arquivo versionado

## Testar contra uma cópia do banco (recomendado para migrations)

```bash
# na VPS: gerar dump
docker exec retsys_postgres_container pg_dump -U retsys_dev retsys_db_prod > backup.sql
```
```powershell
# local: subir um Postgres descartável e restaurar
docker run -d --name retsys_local_check -e POSTGRES_USER=retsys_dev -e POSTGRES_PASSWORD=local -e POSTGRES_DB=retsys_db_prod -p 127.0.0.1:55432:5432 postgres:16-alpine
docker cp backup.sql retsys_local_check:/tmp/b.sql
docker exec retsys_local_check psql -U retsys_dev -d retsys_db_prod -f /tmp/b.sql
# rodar a aplicação apontando para a cópia (aplica as migrations nela)
$env:RETSYS_CONNECTION_STRING="Host=127.0.0.1;Port=55432;Database=retsys_db_prod;Username=retsys_dev;Password=local;SSL Mode=Disable"
dotnet run --project RETSYS.Web --no-launch-profile
```
O arquivo `.sql` está no `.gitignore` — nunca versione dumps (contêm dados de clientes).

## Pós-deploy

```bash
docker logs --tail 200 retsys_app_container          # "Applying migration ..." e "Now listening"
docker logs retsys_app_container 2>&1 | grep ISOLAMENTO   # tentativas bloqueadas entre óticas
docker logs retsys_app_container 2>&1 | grep WhatsApp     # rotina diária e falhas de envio
```

Consultas úteis (`docker exec -it retsys_postgres_container psql -U retsys_dev -d retsys_db_prod`):

```sql
-- integridade entre lojas (deve ser 0)
SELECT count(*) FROM ordens_servico o JOIN clientes c ON c."Id" = o."ClienteId" WHERE c."OticaId" <> o."OticaId";
-- hierarquia de óticas
SELECT o."Nome", m."Nome" AS matriz FROM oticas o LEFT JOIN oticas m ON m."Id" = o."MatrizId" ORDER BY 2, 1;
-- usuários por loja
SELECT u."Nome", u."Email", u."Perfil", l."Nome" AS loja FROM usuarios u JOIN oticas l ON l."Id" = u."OticaId" ORDER BY l."Nome", u."Nome";
-- fila de WhatsApp das últimas 24h
SELECT "OticaId", "Tipo", "Status", count(*) FROM mensagens_whatsapp WHERE "CriadoEm" > now() - interval '1 day' GROUP BY 1,2,3;
```

## Rollback

1. `git revert <commit>` e push na `main` (o workflow reconstrói a versão anterior).
2. As migrations deste projeto são aditivas: colunas/tabelas novas ficam no banco sem atrapalhar a versão
   anterior do código. **Não** rode `Down` em produção sem um backup recente.

## Pontos de atenção conhecidos

- A connection string de produção e a senha do Postgres estão versionadas em `appsettings.json` /
  `docker-compose.yml`. O banco só escuta em 127.0.0.1, mas o ideal é migrar para variáveis de ambiente
  (`RETSYS_CONNECTION_STRING`) vindas dos secrets do GitHub, como já é feito com o Spotify.
- Fotos de perfil e de receita ficam no volume `retsys_uploads` (montado em `/app/wwwroot/uploads`) desde 12/2026
  e sobrevivem aos deploys. Antes disso ficavam dentro do container e eram apagadas a cada rebuild — fotos enviadas
  antes dessa data precisam ser enviadas de novo. Inclua o volume no backup:
  `docker run --rm -v retsys-new_retsys_uploads:/d -v $PWD:/b alpine tar czf /b/uploads.tgz -C /d .`
  (o prefixo do volume é o nome da pasta do compose; confira com `docker volume ls`).
- As chaves de Data Protection (cookie de login e tokens do Mercado Pago) ficam no banco (`DataProtectionKeys`)
  desde 12/2026: deploys não deslogam mais ninguém. **Não apague essa tabela** — os tokens das óticas ficariam ilegíveis
  (seria preciso reconectar o Mercado Pago).
