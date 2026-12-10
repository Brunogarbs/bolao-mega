-- 1. VERIFICAÇÃO. Só lê: rode no banco de produção (Neon, SQL Editor) e confira os resultados.
-- Não mostra dados pessoais, só contagens e nomes de objetos.

-- 1.1 Tabelas de papéis do Identity. Esperado: 0 nas três. Se houver linha, NÃO rode a remoção.
SELECT 'papeis' AS tabela, count(*) AS linhas FROM papeis
UNION ALL SELECT 'papel_claims', count(*) FROM papel_claims
UNION ALL SELECT 'usuario_papeis', count(*) FROM usuario_papeis;

-- 1.2 Quem aponta para elas. Esperado: só papel_claims e usuario_papeis.
SELECT conrelid::regclass AS tabela, conname AS chave, confrelid::regclass AS aponta_para
FROM pg_constraint
WHERE contype = 'f' AND confrelid IN ('papeis'::regclass, 'papel_claims'::regclass, 'usuario_papeis'::regclass);

-- 1.3 Nome do grupo é cópia do nome do bolão. Esperado: 0 e 0.
SELECT count(*) FILTER (WHERE b.id IS NULL) AS grupos_sem_bolao,
       count(*) FILTER (WHERE g.nome <> b.nome) AS nomes_diferentes
FROM grupos g LEFT JOIN boloes b ON b.grupo_id = g.id;

-- 1.4 Índices que o banco nunca usou. Esperado: ix_boloes_loteria_concurso com 0.
-- Os únicos e os de chave primária também aparecem com 0, mas garantem regra: não remova por isto.
-- O contador pode zerar quando o Neon reinicia o banco; ele confirma, não decide sozinho.
SELECT s.relname AS tabela, s.indexrelname AS indice, s.idx_scan AS usos, i.indisunique AS unico,
       pg_size_pretty(pg_relation_size(s.indexrelid)) AS tamanho
FROM pg_stat_user_indexes s JOIN pg_index i ON i.indexrelid = s.indexrelid
ORDER BY s.idx_scan, s.relname, s.indexrelname;

SELECT stats_reset AS contadores_desde FROM pg_stat_database WHERE datname = current_database();

-- 1.5 Índices duplicados (mesma tabela, mesmas colunas, mesmo filtro). Esperado: nenhuma linha.
SELECT indrelid::regclass AS tabela, array_agg(indexrelid::regclass) AS indices
FROM pg_index
WHERE indrelid IN (SELECT relid FROM pg_stat_user_tables)
GROUP BY indrelid, indkey::text, indclass::text, coalesce(pg_get_expr(indpred, indrelid), '')
HAVING count(*) > 1;

-- 1.6 Tabelas que existem no banco e o app não conhece (_old, _bkp, teste...). Esperado: nenhuma linha.
SELECT schemaname, relname AS tabela, n_live_tup AS linhas_aproximadas
FROM pg_stat_user_tables
WHERE schemaname <> 'public' OR relname NOT IN (
  '__ef_migrations_history', 'arquivos_dos_comprovantes', 'boloes', 'comprovantes', 'convites', 'data_protection_keys',
  'grupos', 'jogos', 'membros_do_grupo', 'papeis', 'papel_claims', 'participacoes', 'pedidos_de_entrada',
  'precos_da_aposta', 'resultados', 'usuario_claims', 'usuario_logins', 'usuario_papeis', 'usuario_tokens', 'usuarios');

-- 1.7 Views, funções e gatilhos que possam usar as tabelas fora do código. Esperado: nenhuma linha.
SELECT 'view' AS tipo, schemaname || '.' || viewname AS nome FROM pg_views WHERE schemaname NOT IN ('pg_catalog', 'information_schema')
UNION ALL SELECT 'view materializada', schemaname || '.' || matviewname FROM pg_matviews
UNION ALL SELECT 'funcao', n.nspname || '.' || p.proname FROM pg_proc p JOIN pg_namespace n ON n.oid = p.pronamespace
  WHERE n.nspname NOT IN ('pg_catalog', 'information_schema')
UNION ALL SELECT 'gatilho', tgrelid::regclass || '.' || tgname FROM pg_trigger WHERE NOT tgisinternal;

-- 1.8 Migrations aplicadas. Esperado: 11, terminando em 20261210114403_ChaveDeEnvio.
SELECT migration_id FROM __ef_migrations_history ORDER BY migration_id;
