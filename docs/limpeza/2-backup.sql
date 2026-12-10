-- 2. BACKUP das candidatas, no próprio banco. Rode antes da remoção.
-- Para um backup completo, crie antes um branch no Neon ou use pg_dump: este script só cobre o que seria removido.
-- Sem IF NOT EXISTS de propósito: se já houver um backup, o script para em vez de misturar os dois.
BEGIN;

CREATE SCHEMA limpeza_backup;

CREATE TABLE limpeza_backup.papeis AS TABLE papeis;
CREATE TABLE limpeza_backup.papel_claims AS TABLE papel_claims;
CREATE TABLE limpeza_backup.usuario_papeis AS TABLE usuario_papeis;
CREATE TABLE limpeza_backup.grupos_nome AS SELECT id, nome FROM grupos;

-- Cada linha precisa ter o mesmo número nas duas colunas.
SELECT 'papeis' AS tabela, (SELECT count(*) FROM papeis) AS original, (SELECT count(*) FROM limpeza_backup.papeis) AS copia
UNION ALL SELECT 'papel_claims', (SELECT count(*) FROM papel_claims), (SELECT count(*) FROM limpeza_backup.papel_claims)
UNION ALL SELECT 'usuario_papeis', (SELECT count(*) FROM usuario_papeis), (SELECT count(*) FROM limpeza_backup.usuario_papeis)
UNION ALL SELECT 'grupos.nome', (SELECT count(*) FROM grupos), (SELECT count(*) FROM limpeza_backup.grupos_nome);

COMMIT;

-- O índice não tem dados. Para recriar:
--   CREATE INDEX ix_boloes_loteria_concurso ON boloes (loteria, concurso);

-- Depois de alguns dias sem problema, apague o backup:
--   DROP SCHEMA limpeza_backup CASCADE;
