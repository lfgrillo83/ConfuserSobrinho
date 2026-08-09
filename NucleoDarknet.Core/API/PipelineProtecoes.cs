using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Métricas de execução de uma fase de proteção
    /// </summary>
    public class MetricasExecucao
    {
        public string NomeFase { get; set; } = "";
        public long TempoMs { get; set; }
        public int ItensProcessados { get; set; }

        public double TempoMedioMs => ItensProcessados > 0 ? (double)TempoMs / ItensProcessados : 0;

        public override string ToString() =>
            $"{NomeFase}: {TempoMs}ms ({TempoMedioMs.ToString("F2", CultureInfo.InvariantCulture)}ms/item, {ItensProcessados} itens)";
    }

    /// <summary>
    /// Pipeline que gerencia a execução de fases de proteção
    /// Mantém listas separadas de pre-fases, fases e pos-fases para cada etapa
    /// </summary>
    public class PipelineProtecoes
    {
        /// <summary>
        /// Estrutura que agrupa as três categorias de fases para uma etapa
        /// </summary>
        private class GrupoFases
        {
            public List<FaseProtecao> PreFases { get; } = new List<FaseProtecao>();
            public List<FaseProtecao> Fases { get; } = new List<FaseProtecao>();
            public List<FaseProtecao> PosFases { get; } = new List<FaseProtecao>();
        }

        /// <summary>
        /// Dicionário: Etapa -> GrupoFases
        /// </summary>
        private Dictionary<EtapaExecutacao, GrupoFases> _fases =
            new Dictionary<EtapaExecutacao, GrupoFases>();

        private ContextoExecucao _contexto;

        public PipelineProtecoes(ContextoExecucao contexto)
        {
            _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));

            // Inicializar grupos para cada etapa
            foreach (EtapaExecutacao etapa in Enum.GetValues(typeof(EtapaExecutacao)))
            {
                _fases[etapa] = new GrupoFases();
            }
        }

        /// <summary>
        /// Insere uma fase antes de uma etapa
        /// </summary>
        public void InserirPreFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            if (!_fases.ContainsKey(etapa))
                throw new ArgumentOutOfRangeException(nameof(etapa), $"Etapa {etapa} inválida");

            _fases[etapa].PreFases.Add(fase);
            fase.Etapa = etapa;
        }

        /// <summary>
        /// Insere uma fase dentro de uma etapa
        /// </summary>
        public void InserirFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            if (!_fases.ContainsKey(etapa))
                throw new ArgumentOutOfRangeException(nameof(etapa), $"Etapa {etapa} inválida");

            _fases[etapa].Fases.Add(fase);
            fase.Etapa = etapa;
        }

        /// <summary>
        /// Insere uma fase após uma etapa
        /// </summary>
        public void InserirPosFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            if (!_fases.ContainsKey(etapa))
                throw new ArgumentOutOfRangeException(nameof(etapa), $"Etapa {etapa} inválida");

            _fases[etapa].PosFases.Add(fase);
            fase.Etapa = etapa;
        }

        /// <summary>
        /// Obtém todas as fases de uma etapa (pre + fases + pos)
        /// </summary>
        public IReadOnlyList<FaseProtecao> ObterFases(EtapaExecutacao etapa)
        {
            if (!_fases.ContainsKey(etapa))
                throw new ArgumentOutOfRangeException(nameof(etapa), $"Etapa {etapa} inválida");

            var grupo = _fases[etapa];
            var todasAsFases = new List<FaseProtecao>();
            todasAsFases.AddRange(grupo.PreFases);
            todasAsFases.AddRange(grupo.Fases);
            todasAsFases.AddRange(grupo.PosFases);
            return todasAsFases.AsReadOnly();
        }

        /// <summary>
        /// Obtém todas as fases de todas as etapas
        /// </summary>
        public IEnumerable<FaseProtecao> ObterTodasAsFases()
        {
            foreach (var grupo in _fases.Values)
            {
                foreach (var fase in grupo.PreFases)
                    yield return fase;
                foreach (var fase in grupo.Fases)
                    yield return fase;
                foreach (var fase in grupo.PosFases)
                    yield return fase;
            }
        }

        /// <summary>
        /// Executa uma etapa específica (pre-fases, depois fases, depois pos-fases)
        /// </summary>
        public void ExecutarEtapa(EtapaExecutacao etapa, IEnumerable<object> alvos)
        {
            if (!_fases.ContainsKey(etapa))
                throw new ArgumentOutOfRangeException(nameof(etapa), $"Etapa {etapa} inválida");

            var grupo = _fases[etapa];
            var todasAsFases = ObterFases(etapa);
            var alvosLista = alvos as List<object> ?? alvos.ToList();
            var metricas = new List<MetricasExecucao>();

            _contexto.Logger.Debug($"Executando etapa: {etapa} ({todasAsFases.Count} fases)");

            // Executar na ordem: pre-fases, fases, pos-fases
            foreach (var fase in todasAsFases)
            {
                _contexto.VerificarCancelamento();

                var parametros = new ParametrosProtecao
                {
                    Contexto = _contexto,
                    Alvos = alvosLista
                };

                var sw = Stopwatch.StartNew();
                try
                {
                    fase.Executar(_contexto, parametros);
                }
                catch (Exception ex)
                {
                    _contexto.Logger.Erro($"Erro na fase '{fase.Nome}': {ex.Message}");
                    throw;
                }
                finally
                {
                    sw.Stop();
                    metricas.Add(new MetricasExecucao
                    {
                        NomeFase = fase.Nome,
                        TempoMs = sw.ElapsedMilliseconds,
                        ItensProcessados = alvosLista.Count
                    });
                }
            }

            // Log agregado das métricas
            if (metricas.Count > 0)
            {
                long tempoTotal = metricas.Sum(m => m.TempoMs);
                _contexto.Logger.Debug($"Etapa {etapa} concluída em {tempoTotal}ms");
                foreach (var m in metricas)
                {
                    _contexto.Logger.Debug($"  {m}");
                }
            }
        }

        /// <summary>
        /// Executa todas as etapas em ordem
        /// </summary>
        public void ExecutarTodas(IEnumerable<object> alvos)
        {
            foreach (EtapaExecutacao etapa in Enum.GetValues(typeof(EtapaExecutacao)))
            {
                _contexto.VerificarCancelamento();
                ExecutarEtapa(etapa, alvos);
            }
        }

        /// <summary>
        /// Conta total de fases registradas
        /// </summary>
        public int ContarFases()
        {
            int total = 0;
            foreach (var grupo in _fases.Values)
            {
                total += grupo.PreFases.Count;
                total += grupo.Fases.Count;
                total += grupo.PosFases.Count;
            }
            return total;
        }
    }
}
