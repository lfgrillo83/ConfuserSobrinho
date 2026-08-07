using System;
using System.Collections.Generic;
using System.Linq;

namespace NucleoDarknet.Core.API
{
    /// <summary>
    /// Pipeline que gerencia a execução de fases de proteção
    /// </summary>
    public class PipelineProtecoes
    {
        /// <summary>
        /// Dicionário: Etapa -> Lista de fases
        /// </summary>
        private Dictionary<EtapaExecutacao, List<FaseProtecao>> _fases =
            new Dictionary<EtapaExecutacao, List<FaseProtecao>>();

        private ContextoExecucao _contexto;

        public PipelineProtecoes(ContextoExecucao contexto)
        {
            _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));

            // Inicializar listas para cada etapa
            foreach (EtapaExecutacao etapa in Enum.GetValues(typeof(EtapaExecutacao)))
            {
                _fases[etapa] = new List<FaseProtecao>();
            }
        }

        /// <summary>
        /// Insere uma fase antes de uma etapa
        /// </summary>
        public void InserirPreFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            var etapaAnterior = (EtapaExecutacao)(etapa - 1);
            if (etapaAnterior >= 0)
            {
                _fases[etapaAnterior].Add(fase);
                fase.Etapa = etapaAnterior;
            }
        }

        /// <summary>
        /// Insere uma fase dentro de uma etapa
        /// </summary>
        public void InserirFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            _fases[etapa].Add(fase);
            fase.Etapa = etapa;
        }

        /// <summary>
        /// Insere uma fase após uma etapa
        /// </summary>
        public void InserirPosFase(EtapaExecutacao etapa, FaseProtecao fase)
        {
            if (fase == null)
                throw new ArgumentNullException(nameof(fase));

            var etapaProxima = (EtapaExecutacao)(etapa + 1);
            if (etapaProxima <= EtapaExecutacao.Salvar)
            {
                _fases[etapaProxima].Add(fase);
                fase.Etapa = etapaProxima;
            }
        }

        /// <summary>
        /// Obtém todas as fases de uma etapa
        /// </summary>
        public IReadOnlyList<FaseProtecao> ObterFases(EtapaExecutacao etapa)
        {
            return _fases[etapa].AsReadOnly();
        }

        /// <summary>
        /// Obtém todas as fases
        /// </summary>
        public IEnumerable<FaseProtecao> ObterTodasAsFases()
        {
            return _fases.Values.SelectMany(x => x);
        }

        /// <summary>
        /// Executa uma etapa específica
        /// </summary>
        public void ExecutarEtapa(EtapaExecutacao etapa, IEnumerable<object> alvos)
        {
            var fases = _fases[etapa];
            _contexto.Logger.Debug($"Executando etapa: {etapa} ({fases.Count} fases)");

            foreach (var fase in fases)
            {
                _contexto.VerificarCancelamento();

                var parametros = new ParametrosProtecao
                {
                    Contexto = _contexto,
                    Alvos = alvos
                };

                try
                {
                    fase.Executar(_contexto, parametros);
                }
                catch (Exception ex)
                {
                    _contexto.Logger.Erro($"Erro na fase '{fase.Nome}': {ex.Message}");
                    throw;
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
            return _fases.Values.Sum(x => x.Count);
        }
    }
}
