# MyCar Manutenção – API

Backend do app **Histórico do Veículo** (Flutter): revisões e manutenções, combustível,
pneus/óleo/peças, lembretes e relatório para venda. ASP.NET Core (.NET 10) + PostgreSQL.

## Como rodar

1. PostgreSQL rodando em `localhost:5433` (connection string em `appsettings.json`).
2. Chave do JWT (fica fora do código, em *user-secrets*). Ela já foi gerada nesta máquina;
   em outra máquina, rode:
   ```bash
   dotnet user-secrets set "Jwt:Key" "<string aleatória com 64+ caracteres>" --project MyCarManutecao
   ```
3. `dotnet run --project MyCarManutecao --launch-profile https`
   - Em Development as **migrations são aplicadas automaticamente**.
   - Swagger: **https://localhost:7144/swagger** (ou http://localhost:5274/swagger)
   - Health check: `/health`

Nova migration: `dotnet ef migrations add NomeDaMigration -o Data/Migrations --project MyCarManutecao`

## Containers (Docker)

PostgreSQL e RustFS (storage) rodando no Docker:

![Containers no Docker](MyCarManutecao/print/docker.png)

## Fotos e notas fiscais (RustFS / S3)

Os arquivos ficam no container **MyCarStorage** (RustFS, compatível com S3, porta 9000; console em
http://localhost:9001). O banco guarda só os metadados. O bucket privado `mycar-files` é criado
automaticamente quando a API sobe.

As credenciais ficam em *user-secrets* (já configuradas nesta máquina). Em outra máquina:
```bash
dotnet user-secrets set "Storage:AccessKey" "<RUSTFS_ACCESS_KEY>" --project MyCarManutecao
dotnet user-secrets set "Storage:SecretKey" "<RUSTFS_SECRET_KEY>" --project MyCarManutecao
```
Se a API rodar dentro da rede Docker `MyCarManutencaoNetwork`, use `Storage__ServiceUrl=http://MyCarStorage:9000`.

- O tipo do arquivo é conferido pelos **bytes do arquivo** (não pela extensão): foto = JPEG/PNG/WEBP até 10 MB;
  nota = PDF (ou foto da nota) até 20 MB.
- **Fotos em vários ângulos (base para o 3D):** cada veículo tem uma galeria de até 120 fotos. Envie **uma
  requisição por foto** (`POST /api/vehicles/{id}/photos`, multipart) com:
  - `angle`: `front`, `frontRight`, `right`, `rearRight`, `rear`, `rearLeft`, `left`, `frontLeft`, `top`, `interior`, `engine`, `other`
  - `azimuth_degrees` (0–359.9, 0 = frente, sentido horário visto de cima; se omitido, vem do `angle`: frente 0, direita 90, traseira 180, esquerda 270)
  - `elevation_degrees` (-90 a 90, 0 = altura do carro), `sequence` (ordem de captura; se omitido, vai para o final) e `is_cover`
  - A lista volta ordenada por `sequence`. A primeira foto vira capa automaticamente (`photo_url` do veículo);
    se a capa for apagada, a próxima assume. `DELETE /api/vehicles/{id}/photos` apaga todas (refazer a captura).
  - Envie `sequence` no app quando subir as fotos em paralelo, para garantir a ordem.
- O nome do objeto no bucket é montado com IDs (`users/{user}/vehicles/{veiculo}/...`), nunca com o nome enviado.
- Download passa pela API (exige token e checa o dono). O storage não fica exposto para o app.
- Excluir o veículo ou a conta apaga também os arquivos no storage.

No Flutter, as imagens precisam do header: `Image.network(baseUrl + photo_url, headers: {'Authorization': 'Bearer $token'})`.

## Login com Google

1. No [Google Cloud Console](https://console.cloud.google.com/apis/credentials) crie os
   OAuth Client IDs (Android, iOS e **Web**).
2. Coloque os IDs na configuração (user-secrets ou appsettings):
   ```bash
   dotnet user-secrets set "Authentication:Google:ClientIds:0" "xxxx.apps.googleusercontent.com"
   ```
3. No Flutter, use `google_sign_in` com `serverClientId` = Client ID **Web**, pegue o
   `idToken` e envie para `POST /api/auth/google` `{ "id_token": "..." }`.
   A API valida assinatura, emissor, expiração e audience do token. Se não houver conta, ela é criada.

## Manutenção recorrente ("o que vier primeiro")

Ex.: revisão feita aos 10.000 km → a próxima é aos **20.000 km ou em 12 meses, o que vier primeiro**.

```json
POST /api/vehicles/{vehicleId}/reminders
{ "type": "revision", "title": "Revisão", "interval_km": 10000, "interval_months": 12,
  "last_done_date": "2026-01-10", "last_done_odometer": 10000 }
```

- A API estima **em que data a km será atingida** usando a média de km/dia do histórico
  (abastecimentos + manutenções dos últimos 12 meses). Quem roda pouco tem o vencimento
  pela data (`due_by: "date"`) e quem roda muito, pela km (`due_by: "km"`).
- Cada lembrete volta com `status` (`overdue`, `dueSoon`, `upcoming`, `done`), `due_by`,
  `days_remaining`, `km_remaining`, `estimated_km_due_date` e `effective_due_date`.
  "Em breve" = 30 dias ou 1.000 km (mesma regra do app).
- **Ciclo automático:** ao cadastrar uma manutenção de revisão, troca de óleo, pneus ou freios,
  o lembrete do mesmo tipo é concluído e o próximo ciclo é agendado a partir da data/km dela.
  Também dá para concluir manualmente: `POST /api/reminders/{id}/complete`.
- Lembretes simples (só `due_date` e/ou `due_odometer`) continuam funcionando como antes.

## Notificações

Um job em segundo plano (`Notifications:CheckIntervalMinutes`, padrão 6 h) verifica os lembretes e
gera **um aviso quando entra em "vence em breve" e outro quando fica "atrasado"**, sem repetir.
Os avisos ficam em `GET /api/notifications` (caixa de entrada do app, com `unread_count`).

**Push no celular (opcional, Firebase Cloud Messaging):**
1. No console do Firebase: *Configurações do projeto → Contas de serviço → Gerar nova chave privada*.
2. Salve o JSON **fora do repositório** e aponte `Firebase:CredentialsPath` para ele
   (`dotnet user-secrets set "Firebase:CredentialsPath" "C:\\segredos\\firebase.json"`).
3. No Flutter (`firebase_messaging`), após o login envie o token:
   `POST /api/notifications/devices { "token": "...", "platform": "android" }`.
   No logout, chame `POST /api/notifications/devices/unregister`.

Sem o Firebase configurado, tudo funciona igual, mas os avisos aparecem só dentro do app.

## Arquitetura (MVC + camadas, SOLID)

```
Controllers/     → recebem HTTP, validam DTO e delegam (sem regra de negócio)
Services/        → regras de negócio (interfaces + implementações)
Repositories/    → acesso a dados (Repository + Unit of Work, genérico para registros do veículo)
Models/          → entidades e enums do domínio
DTOs/            → contratos de entrada/saída (JSON snake_case = contrato do Flutter)
Data/            → DbContext, mapeamentos EF e migrations
Security/        → JWT, hash de senha, validação do Google, usuário atual
Middlewares/     → tratamento global de erros (envelope { sucesso, mensagem, objeto }) e headers de segurança
Extensions/      → composition root (injeção de dependência)
```

## Segurança

- Senhas com **PBKDF2-HMAC-SHA512 (100k iterações)**, política de senha forte.
- **JWT de 15 min** (HS256, issuer/audience/lifetime validados) e **refresh token de 14 dias**
  com **rotação**. No banco só fica o hash SHA-256. Se um token antigo for reutilizado, a sessão inteira é revogada.
- **Security stamp**: trocar a senha ou chamar `logout-all` invalida na hora os access tokens já emitidos.
- **Bloqueio de conta** após 5 senhas erradas (15 min), mensagens genéricas e tempo de resposta
  constante (evita descobrir quais e-mails existem).
- **Rate limiting**: 10 req/min por IP nas rotas de auth; 120 req/min no geral.
- **Autorização por padrão**: toda rota exige token, salvo `[AllowAnonymous]`. Toda consulta é
  filtrada pelo dono, então acessar um registro de outro usuário retorna 404 (proteção contra IDOR).
- Proteção contra *pre-account takeover* ao vincular Google a uma conta não verificada.
- Headers OWASP (CSP, nosniff, X-Frame-Options...), HSTS/HTTPS em produção, CORS restrito,
  body limitado a 1 MB, erros sem stack trace, exclusão de conta (LGPD).

**Produção:** defina `Jwt:Key`, a connection string e os Google ClientIds via variáveis de ambiente
ou cofre de segredos (ex.: `Jwt__Key`). Nunca deixe essas chaves no `appsettings.json`.

## Endpoints

| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/auth/register` | Criar conta |
| POST | `/api/auth/login` | Login e-mail/senha |
| POST | `/api/auth/google` | Login/cadastro com Google |
| POST | `/api/auth/refresh` | Renovar tokens |
| POST | `/api/auth/logout` · `/logout-all` | Encerrar sessão / todas |
| POST | `/api/auth/change-password` | Trocar/definir senha |
| GET/DELETE | `/api/account/me` | Meus dados / excluir conta |
| GET/POST | `/api/vehicles` | Listar / cadastrar veículos |
| GET/PUT/DELETE | `/api/vehicles/{id}` | Veículo |
| GET | `/api/vehicles/{id}/health` | Saúde (motor, bateria, pneus, freios) |
| GET | `/api/vehicles/{id}/fuel-stats` | Consumo médio, custo/km, gasto no mês |
| GET | `/api/vehicles/{id}/history-summary` | Resumo para venda |
| GET/POST | `/api/vehicles/{vehicleId}/maintenances` | Manutenções |
| GET/PUT/DELETE | `/api/maintenances/{id}` | Manutenção |
| GET/POST | `/api/vehicles/{vehicleId}/fuel-records` | Abastecimentos |
| GET/PUT/DELETE | `/api/fuel-records/{id}` | Abastecimento |
| GET/POST | `/api/vehicles/{vehicleId}/reminders` | Lembretes |
| GET/PUT/DELETE | `/api/reminders/{id}` | Lembrete |
| PATCH | `/api/reminders/{id}/done?value=true` | Concluir lembrete |
| POST | `/api/reminders/{id}/complete` | Concluir e agendar o próximo ciclo |
| GET | `/api/reminders/upcoming?only_alerts=true` | Vencidos/em breve de todos os veículos |
| GET/POST/DELETE | `/api/vehicles/{id}/photos` | Galeria de fotos (listar / enviar uma / apagar todas) |
| GET/PUT/DELETE | `/api/vehicle-photos/{id}` | Dados da foto (ângulo, azimute, elevação, ordem, capa) |
| GET | `/api/vehicle-photos/{id}/file` | Imagem |
| GET/POST | `/api/vehicles/{vehicleId}/documents?maintenance_id=` | Notas fiscais (upload multipart `file`, `title`, `maintenance_id`) |
| GET/PUT/DELETE | `/api/documents/{id}` | Metadados da nota |
| GET | `/api/documents/{id}/download?inline=true` | Baixar / abrir a nota |
| GET | `/api/notifications` | Caixa de entrada de avisos |
| PATCH | `/api/notifications/{id}/read` · POST `/read-all` | Marcar como lido |
| POST | `/api/notifications/devices` · `/devices/unregister` | Registrar/remover aparelho (push) |
