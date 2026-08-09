using System;
using System.Collections.Generic;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NucleoDarknet.Core.API;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Fase de mangling de switch statements
    /// Converte switch em série de jumps indiretos para ofuscar lógica
    /// </summary>
    public class FaseSwitchMangling : FaseProtecao
    {
        private readonly PredicadoOpacoManager _predicados;

        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Switch Statement Mangling";

        public FaseSwitchMangling(ProtecaoBase protecao, PredicadoOpacoManager predicados)
            : base(protecao)
        {
            _predicados = predicados ?? throw new ArgumentNullException(nameof(predicados));
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (parametros?.Alvos == null)
                return;

            int processados = 0;
            foreach (var alvo in parametros.Alvos)
            {
                if (alvo is MethodDef metodoDef)
                {
                    contexto.VerificarCancelamento();

                    // Placeholder: será implementado em Semana 5
                    // Aqui seria: analisar IL, encontrar switch, transformar em jumps

                    processados++;
                }
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos analisados");
        }

        /// <summary>
        /// Analisa um método em busca de switch statements
        /// </summary>
        private void AnalisarSwitchStatements(MethodDef metodo)
        {
            if (metodo.Body?.Instructions == null)
                return;

            // Placeholder: implementar em Semana 5
            // Padrão IL de switch:
            // - ldarg.0 (carregar valor a fazer match)
            // - switch(label1, label2, label3)
            // - ... (fallthrough)
            //
            // Transformação:
            // - Converter em série de if/else com predicados opacos
            // - Usar jumps indiretos via tabelas
            // - Adicionar dead code entre branches
        }
    }

    /// <summary>
    /// Fase de injeção de junk code
    /// Adiciona código morto entre instruções reais para ofuscar análise
    /// </summary>
    public class FaseJunkCodeInjection : FaseProtecao
    {
        private readonly PredicadoOpacoManager _predicados;
        private readonly bool _habilitado;
        private readonly Random _random = new Random();

        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Junk Code Injection";

        public FaseJunkCodeInjection(ProtecaoBase protecao, PredicadoOpacoManager predicados, bool habilitado)
            : base(protecao)
        {
            _predicados = predicados ?? throw new ArgumentNullException(nameof(predicados));
            _habilitado = habilitado;
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (!_habilitado || parametros?.Alvos == null)
                return;

            int processados = 0;
            int codigoInjetado = 0;

            foreach (var alvo in parametros.Alvos)
            {
                if (alvo is MethodDef metodoDef)
                {
                    contexto.VerificarCancelamento();

                    codigoInjetado += InjetarCodigoMorto(metodoDef);
                    processados++;
                }
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos processados, " +
                $"{codigoInjetado} instruções injetadas");
        }

        /// <summary>
        /// Injeta código morto em um método
        /// Retorna o número de instruções injetadas
        /// </summary>
        private int InjetarCodigoMorto(MethodDef metodo)
        {
            if (metodo.Body?.Instructions == null)
                return 0;

            // Copiar instruções originais para processamento seguro
            var instrucoes = metodo.Body.Instructions;
            var novasInstrucoes = new List<Instruction>();
            int injetadas = 0;

            for (int i = 0; i < instrucoes.Count; i++)
            {
                var instrucao = instrucoes[i];
                novasInstrucoes.Add(instrucao);

                // Decidir se injeta após essa instrução
                if (DeveInjetarAposInstrucao(instrucao, i, instrucoes.Count))
                {
                    // Criar predicado opaco (sempre falso)
                    var idPredicado = _predicados.CriarPredicadoFalso();

                    // Emitir IL do predicado (deixa 0 na pilha)
                    var ilPredicado = _predicados.EmitirPredicado(idPredicado);
                    foreach (var inst in ilPredicado)
                    {
                        novasInstrucoes.Add(inst);
                    }
                    injetadas += ilPredicado.Count;

                    // Criar label para pular o dead code
                    var labelPulo = new Instruction(dnlib.DotNet.Emit.OpCodes.Nop);

                    // Adicionar brfalse para pular o bloco de junk code (já que sempre false)
                    novasInstrucoes.Add(Instruction.Create(dnlib.DotNet.Emit.OpCodes.Brfalse, labelPulo));
                    injetadas++;

                    // Gerar junk code (3-5 instruções aleatórias)
                    int quantidadeJunk = _random.Next(3, 6);
                    for (int j = 0; j < quantidadeJunk; j++)
                    {
                        var instJunk = GerarInstrucaoJunk();
                        novasInstrucoes.Add(instJunk);
                        injetadas++;
                    }

                    // Adicionar label onde salta
                    novasInstrucoes.Add(labelPulo);
                }
            }

            // Atualizar instruções do método
            metodo.Body.Instructions.Clear();
            foreach (var inst in novasInstrucoes)
            {
                metodo.Body.Instructions.Add(inst);
            }

            // Preservar o max stack original (o código injetado é morto)
            metodo.Body.KeepOldMaxStack = true;

            // Simplificar branches para usar short/long conforme necessário
            metodo.Body.SimplifyBranches();
            metodo.Body.OptimizeBranches();

            return injetadas;
        }

        /// <summary>
        /// Define se deve injetar após uma instrução específica
        /// </summary>
        private bool DeveInjetarAposInstrucao(Instruction instrucao, int indice, int totalInstrucoes)
        {
            // Não injetar após ret, throw ou jmp
            if (instrucao.OpCode.Code == dnlib.DotNet.Emit.Code.Ret ||
                instrucao.OpCode.Code == dnlib.DotNet.Emit.Code.Throw ||
                instrucao.OpCode.Code == dnlib.DotNet.Emit.Code.Jmp)
            {
                return false;
            }

            // Não injetar após a última instrução
            if (indice >= totalInstrucoes - 1)
            {
                return false;
            }

            // Injetar com probabilidade 50% para variar
            return _random.Next(2) == 0;
        }

        /// <summary>
        /// Gera uma instrução aleatória morta para junk code
        /// </summary>
        private Instruction GerarInstrucaoJunk()
        {
            var escolha = _random.Next(6);

            return escolha switch
            {
                0 => Instruction.Create(OpCodes.Nop),
                1 => Instruction.Create(OpCodes.Ldc_I4_0),
                2 => Instruction.Create(OpCodes.Ldc_I4_1),
                3 => Instruction.Create(OpCodes.Add),
                4 => Instruction.Create(OpCodes.Sub),
                _ => Instruction.Create(OpCodes.Pop)
            };
        }
    }
}
