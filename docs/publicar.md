# Como publicar de graça

| Parte | Onde | Limites do plano gratuito |
|---|---|---|
| Site (`web/`) e envio de e-mail | Vercel | só uso pessoal, não comercial |
| Api | Render | dorme com 15 minutos sem uso; a primeira visita depois disso espera até cerca de 1 minuto |
| Banco | Neon | 1 GB; dá para voltar no tempo até 6 horas |

Depois da primeira vez, todo push na `main` publica sozinho. Os limites mudam: confira nas páginas de cada serviço.

Antes de começar, gere uma [senha de app do Google](https://myaccount.google.com/apppasswords) **nova**, só para produção.
Digite senhas e endereços de banco direto nos painéis: nunca no repositório, em chat ou em e-mail.

## 1. Neon: banco

1. Crie a conta em <https://neon.com> entrando com o GitHub.
2. Crie um projeto chamado `bolao-mega`, com **Postgres 17** e região **AWS US East 1 (N. Virginia)**.
3. Clique em **Connect**, **desligue** a opção **Connection pooling** e copie o endereço que começa com `postgresql://`.
   Ele contém a senha do banco: trate como senha.

## 2. Render: Api

1. Crie a conta em <https://dashboard.render.com> entrando com o GitHub.
2. Clique em **New > Blueprint** e escolha o repositório `bolao-mega`.
3. Preencha os dois valores pedidos:

   | Variável | O que colocar |
   |---|---|
   | `ConnectionStrings__Bolao` | o endereço do Neon |
   | `App__UrlDoFront` | `https://bolao-mega.vercel.app` (provisório, você acerta no passo 4) |

4. Confira que o plano do serviço é **Free** e confirme. A primeira publicação leva alguns minutos e já cria as tabelas.
5. Abra o serviço `bolao-api` e copie o endereço (`https://bolao-api-xxxx.onrender.com`). Em `/health` deve aparecer `Healthy`.
6. Em **Environment**, copie o valor de `App__SegredoDoFront`. Você vai usá-lo no próximo passo.

## 3. Vercel: site e e-mail

1. Crie a conta em <https://vercel.com> entrando com o GitHub, no plano **Hobby**.
2. Clique em **Add New > Project** e importe `bolao-mega`.
3. Em **Root Directory**, escolha `web`. Sem isso a publicação falha.
4. Em **Environment Variables**, adicione:

   | Variável | O que colocar |
   |---|---|
   | `API_URL` | o endereço da Api no Render |
   | `SEGREDO_DO_FRONT` | o valor de `App__SegredoDoFront` |
   | `EMAIL_USUARIO` | seu Gmail |
   | `EMAIL_SENHA` | a senha de app nova |
   | `CONTATO_PRIVACIDADE` | e-mail de contato que aparece na página de privacidade (é público) |

5. Clique em **Deploy** e copie o endereço de produção do site.

## 4. Ligar os dois

No Render, em `bolao-api` > **Environment**, troque `App__UrlDoFront` pelo endereço de produção do site e salve.
É por ele que a Api pede os e-mails, e é ele que vai nos links. Com o endereço errado, nenhum e-mail sai.

## 5. Conferir

- [ ] Criar uma conta e receber o e-mail (olhe também o spam).
- [ ] O link do e-mail abre o site publicado, não `localhost`.
- [ ] Entrar, criar um bolão e abrir o convite em outro celular.

O banco começa vazio: as contas e os bolões da sua máquina não vão junto.

## Se o e-mail não chegar

Veja em **Logs** no Render a linha do e-mail:

- **"O site respondeu 401":** `SEGREDO_DO_FRONT` é diferente de `App__SegredoDoFront`. Depois de corrigir na Vercel, publique o site de novo.
- **"O site respondeu 422":** o Gmail recusou. Confira `EMAIL_USUARIO` e `EMAIL_SENHA`.
- **"O site respondeu 307" ou "308":** `App__UrlDoFront` não é o endereço final do site.

## Domínio próprio (opcional, pago)

Adicione o domínio na Vercel (**Settings > Domains**), siga as instruções de DNS e repita o passo 4 com o endereço novo.

## Dia a dia

- **Publicação com erro:** a Api atualiza o banco ao subir. Se falhar, a versão antiga continua no ar; veja o motivo em **Logs**.
- **Mudança que quebra compatibilidade:** site e Api publicam em separado e podem ficar alguns minutos em versões diferentes. Publique a Api primeiro.
- **Backup:** 6 horas é pouco. De vez em quando, e antes de mudanças grandes, guarde uma cópia com `pg_dump` (Postgres 17) em lugar seguro: ela tem dados pessoais.
- **Trocar a senha do e-mail:** gere outra no Google, atualize `EMAIL_SENHA` na Vercel, publique de novo e apague a antiga.
- **Trocar `Jwt__Chave`:** desconecta todo mundo.

## Tirar a espera (cerca de US$ 7 por mês)

No `render.yaml`, troque `plan: free` por `plan: 0.5c-512mb` e faça push. A Api deixa de dormir; o resto continua igual e gratuito.
