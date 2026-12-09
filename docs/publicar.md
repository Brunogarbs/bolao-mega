# Como publicar

O site (`web/`) vai para a **Vercel**. A Api e o banco vão para o **Render**, descritos em [`render.yaml`](../render.yaml).
Depois da primeira vez, todo push na `main` publica sozinho.

Custo previsto: cerca de US$ 13,30 por mês no Render (Api US$ 7, banco US$ 6, 1 GB de disco US$ 0,30) e zero na Vercel.
O plano gratuito da Vercel é só para uso pessoal, não comercial. Confira os preços antes de confirmar.

Antes de começar, tenha uma [senha de app do Google](https://myaccount.google.com/apppasswords) **nova**, só para produção.
Digite as senhas direto nos painéis: nunca no repositório, em chat ou em e-mail.

## 1. Render: Api e banco

1. Confirme que a `main` com o `render.yaml` está no GitHub.
2. Crie a conta em <https://dashboard.render.com> entrando com o GitHub e cadastre o cartão.
3. Clique em **New > Blueprint** e escolha o repositório `bolao-mega`.
4. O Render pede quatro valores:

   | Variável | O que colocar |
   |---|---|
   | `App__UrlDoFront` | `https://bolao-mega.vercel.app` (provisório, você acerta no passo 3) |
   | `Email__Usuario` | seu Gmail |
   | `Email__Senha` | a senha de app nova |
   | `Email__Remetente` | o mesmo Gmail |

5. Confira os valores cobrados e confirme. O banco é criado e atualizado antes de a Api subir.
6. Abra o serviço `bolao-api` e copie o endereço (`https://bolao-api-xxxx.onrender.com`). Em `/health` deve aparecer `Healthy`.
7. Em **Environment**, copie o valor de `App__SegredoDoFront`. Você vai usá-lo no próximo passo.

## 2. Vercel: site

1. Crie a conta em <https://vercel.com> entrando com o GitHub.
2. Clique em **Add New > Project** e importe `bolao-mega`.
3. Em **Root Directory**, escolha `web`. Sem isso a publicação falha.
4. Em **Environment Variables**, adicione:

   | Variável | O que colocar |
   |---|---|
   | `API_URL` | o endereço da Api no Render |
   | `SEGREDO_DO_FRONT` | o valor de `App__SegredoDoFront` |
   | `CONTATO_PRIVACIDADE` | e-mail de contato que aparece na página de privacidade (é público) |

5. Clique em **Deploy** e copie o endereço do site.

## 3. Ligar os dois

No Render, em `bolao-api` > **Environment**, troque `App__UrlDoFront` pelo endereço real do site, sem barra no final, e salve.
É esse endereço que vai nos links dos e-mails.

## 4. Conferir

- [ ] Criar uma conta e receber o e-mail (olhe também o spam).
- [ ] O link do e-mail abre o site publicado, não `localhost`.
- [ ] Entrar, criar um bolão e abrir o convite em outro celular.

O banco começa vazio: as contas e os bolões da sua máquina não vão junto.

## Domínio próprio (opcional)

Adicione o domínio na Vercel (**Settings > Domains**), siga as instruções de DNS e repita o passo 3 com o endereço novo.

## Dia a dia

- **Publicação com erro:** se a atualização do banco falhar, a versão antiga da Api continua no ar. Veja o motivo em **Events** e **Logs**.
- **Mudança que quebra compatibilidade:** site e Api publicam em separado e podem ficar alguns minutos em versões diferentes. Publique a Api primeiro.
- **Backup:** o Render permite voltar o banco para qualquer momento dos últimos 3 dias. Antes de mudanças grandes, faça uma cópia em **Recovery > Create export** e baixe.
- **Trocar a senha do e-mail:** gere outra no Google, atualize `Email__Senha` e apague a antiga.
- **Trocar `Jwt__Chave`:** desconecta todo mundo.
- **Trocar `App__SegredoDoFront`:** atualize `SEGREDO_DO_FRONT` na Vercel e publique o site de novo. Se os dois diferirem, o site funciona, mas todos dividem o mesmo limite de tentativas de login.
