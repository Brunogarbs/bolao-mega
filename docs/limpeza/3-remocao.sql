-- 3. REMOÇÃO, só dos itens de certeza ALTA. Rode a verificação e o backup antes.
--
-- NÃO RODE: ficou só como registro. A remoção é feita pela migration SemPapeisNemNomeDoGrupo, aplicada quando a Api
-- sobe. Rodar este arquivo antes dela faria a migration falhar e a Api não subiria.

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

-- 3.3 grupos.nome sai em três publicações, porque a Api que está no ar durante a troca ainda usa a coluna:
--   1ª (SemPapeisNemNomeDoGrupo):  a coluna ganha valor padrão e a Api para de gravar.
--   2ª (NomeDoGrupoForaDoModelo):  o banco não muda; a Api para de citar a coluna nas consultas.
--   3ª:                            ALTER TABLE grupos DROP COLUMN nome;
