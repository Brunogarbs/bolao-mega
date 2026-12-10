-- 3. REMOÇÃO, só dos itens de certeza ALTA. Rode a verificação e o backup antes.
--
-- ATENÇÃO: neste projeto quem muda o banco são as migrations do EF, aplicadas sozinhas quando a Api sobe.
-- O caminho recomendado é uma migration com estes mesmos comandos, e não rodar este arquivo à mão. Se rodar à mão,
-- a migration correspondente precisa do IF EXISTS, senão a Api não sobe na publicação seguinte.

BEGIN;

-- Outra sessão usando as tabelas? Desiste em vez de travar o app.
SET LOCAL lock_timeout = '5s';

-- Trava de segurança: com qualquer linha nas tabelas, nada é removido.
DO $$
BEGIN
  IF EXISTS (SELECT 1 FROM papeis) OR EXISTS (SELECT 1 FROM papel_claims) OR EXISTS (SELECT 1 FROM usuario_papeis) THEN
    RAISE EXCEPTION 'Há dados nas tabelas de papéis: remoção cancelada.';
  END IF;
END $$;

-- 3.1 Papéis do Identity: o app usa o próprio papel (Dono, Admin, Membro) em membros_do_grupo.
-- Sem CASCADE de propósito: se algo desconhecido depender delas, o banco recusa.
DROP TABLE IF EXISTS usuario_papeis;
DROP TABLE IF EXISTS papel_claims;
DROP TABLE IF EXISTS papeis;

-- 3.2 Índice que nenhuma consulta usa.
DROP INDEX IF EXISTS ix_boloes_loteria_concurso;

COMMIT;

-- 3.3 grupos.nome: NÃO rode junto. A Api que está no ar grava essa coluna, e sem ela ninguém cria bolão.
-- São duas publicações: a primeira deixa a coluna opcional e para de gravar; só a segunda remove.
--   1ª publicação:  ALTER TABLE grupos ALTER COLUMN nome DROP NOT NULL;
--   2ª publicação:  ALTER TABLE grupos DROP COLUMN IF EXISTS nome;
