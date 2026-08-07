using System;
using System.Collections.Generic;
using dnlib.DotNet;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Mantém o mapeamento de símbolos original → ofuscado
    /// Permite reverter renaming com a chave correta
    /// </summary>
    public class TabelaRenaming
    {
        /// <summary>
        /// Entrada na tabela: símbolo original → nome novo
        /// </summary>
        public class EntradaRenaming
        {
            public string SymbolOriginal { get; set; }
            public string NovoNome { get; set; }
            public string TipoSimbolo { get; set; }
            public int Chave { get; set; }

            public EntradaRenaming(string original, string novo, string tipo, int chave)
            {
                SymbolOriginal = original;
                NovoNome = novo;
                TipoSimbolo = tipo;
                Chave = chave;
            }
        }

        private readonly Dictionary<object, EntradaRenaming> _mapeamento =
            new Dictionary<object, EntradaRenaming>(ReferenceEqualityComparer.Instance);

        private readonly GeradorNomesAleatorios _gerador;
        private int _contadorRenomacoes = 0;

        public TabelaRenaming(GeradorNomesAleatorios.NomeEstilo estilo = GeradorNomesAleatorios.NomeEstilo.ASCII)
        {
            _gerador = new GeradorNomesAleatorios(estilo);
        }

        /// <summary>
        /// Registra um renaming: símbolo original → novo nome
        /// </summary>
        public void Registrar(object simbolo, string nomeOriginal, string nomeNovo, string tipoSimbolo)
        {
            if (simbolo == null)
                throw new ArgumentNullException(nameof(simbolo));
            if (string.IsNullOrEmpty(nomeOriginal))
                throw new ArgumentNullException(nameof(nomeOriginal));
            if (string.IsNullOrEmpty(nomeNovo))
                throw new ArgumentNullException(nameof(nomeNovo));

            int chave = GeradorNomesAleatorios.GerarChaveReversivelPara(nomeNovo);
            var entrada = new EntradaRenaming(nomeOriginal, nomeNovo, tipoSimbolo, chave);

            _mapeamento[simbolo] = entrada;
            _contadorRenomacoes++;
        }

        /// <summary>
        /// Obtém o novo nome para um símbolo
        /// </summary>
        public string? ObterNovoNome(object simbolo)
        {
            if (simbolo == null)
                return null;

            if (_mapeamento.TryGetValue(simbolo, out var entrada))
            {
                return entrada.NovoNome;
            }

            return null;
        }

        /// <summary>
        /// Verifica se um símbolo foi renomeado
        /// </summary>
        public bool EstahRenomeado(object simbolo)
        {
            return simbolo != null && _mapeamento.ContainsKey(simbolo);
        }

        /// <summary>
        /// Gera um novo nome aleatório e o registra
        /// </summary>
        public string GerarERegistrar(object simbolo, string nomeOriginal, string tipoSimbolo)
        {
            if (EstahRenomeado(simbolo))
            {
                return _mapeamento[simbolo].NovoNome;
            }

            string novoNome = _gerador.Gerar(8);

            // Evitar nomes que começam com número (inválido em C#)
            while (char.IsDigit(novoNome[0]))
            {
                novoNome = _gerador.Gerar(8);
            }

            Registrar(simbolo, nomeOriginal, novoNome, tipoSimbolo);
            return novoNome;
        }

        /// <summary>
        /// Obtém todas as renomações realizadas
        /// </summary>
        public IEnumerable<EntradaRenaming> ObterTodas()
        {
            return _mapeamento.Values;
        }

        /// <summary>
        /// Total de símbolos renomeados
        /// </summary>
        public int ContarRenomacoes() => _contadorRenomacoes;

        /// <summary>
        /// Limpa a tabela
        /// </summary>
        public void Limpar()
        {
            _mapeamento.Clear();
            _contadorRenomacoes = 0;
        }
    }
}
