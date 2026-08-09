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
            int switchesTransformados = 0;

            foreach (var alvo in parametros.Alvos)
            {
                if (alvo is MethodDef metodoDef)
                {
                    contexto.VerificarCancelamento();

                    var switches = AnalisarSwitchStatements(metodoDef);

                    // Iterar de trás para frente para evitar problemas de índice
                    for (int i = switches.Count - 1; i >= 0; i--)
                    {
                        TransformarSwitch(metodoDef, switches[i]);
                        switchesTransformados++;
                    }

                    processados++;
                }
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos analisados, " +
                $"{switchesTransformados} switches transformados");
        }

        /// <summary>
        /// Classe privada para armazenar informações sobre um switch statement
        /// </summary>
        private class SwitchAnalysis
        {
            public Instruction? SwitchInstruction { get; set; }
            public Instruction? SwitchValue { get; set; }
            public IList<Instruction>? Targets { get; set; }
            public int StartIndex { get; set; }
        }

        /// <summary>
        /// Analisa um método em busca de switch statements
        /// Retorna lista de análises de switch encontrados
        /// </summary>
        private List<SwitchAnalysis> AnalisarSwitchStatements(MethodDef metodo)
        {
            var resultado = new List<SwitchAnalysis>();

            if (metodo.Body?.Instructions == null)
                return resultado;

            var instructions = metodo.Body.Instructions;

            // Procurar por instruções switch
            for (int i = 0; i < instructions.Count; i++)
            {
                var instrucao = instructions[i];

                // Detectar switch: OpCodes.Switch
                if (instrucao.OpCode.Code == dnlib.DotNet.Emit.Code.Switch)
                {
                    // Validações básicas
                    var switchTargets = instrucao.Operand as IList<Instruction>;
                    if (switchTargets == null || switchTargets.Count < 2)
                        continue;

                    // Validar que não há exception handlers cruzando o switch
                    if (metodo.Body.HasExceptionHandlers)
                    {
                        bool cruzaHandler = false;
                        foreach (var handler in metodo.Body.ExceptionHandlers)
                        {
                            // Simplificado: evitar switches dentro de handlers
                            var startIdx = instructions.IndexOf(handler.TryStart);
                            var endIdx = instructions.IndexOf(handler.TryEnd);
                            if (startIdx <= i && i < endIdx)
                            {
                                cruzaHandler = true;
                                break;
                            }
                        }
                        if (cruzaHandler)
                            continue;
                    }

                    // Obter instrução anterior (deve ser o valor testado)
                    Instruction? switchValue = null;
                    if (i > 0)
                    {
                        switchValue = instructions[i - 1];
                    }

                    resultado.Add(new SwitchAnalysis
                    {
                        SwitchInstruction = instrucao,
                        SwitchValue = switchValue,
                        Targets = switchTargets,
                        StartIndex = i
                    });
                }
            }

            return resultado;
        }

        /// <summary>
        /// Transforma um switch em série de comparações e jumps
        /// </summary>
        private void TransformarSwitch(MethodDef metodo, SwitchAnalysis analise)
        {
            if (analise.SwitchInstruction == null || analise.Targets == null)
                return;

            var instructions = metodo.Body.Instructions;
            var switchIdx = instructions.IndexOf(analise.SwitchInstruction);

            if (switchIdx < 0)
                return;

            // Criar lista de novas instruções
            var novasInstrucoes = new List<Instruction>();

            // Copiar tudo antes do switch
            for (int i = 0; i < switchIdx; i++)
            {
                novasInstrucoes.Add(instructions[i]);
            }

            int offsetInsercao = switchIdx;

            // Para cada case (exceto o default)
            for (int caseIdx = 0; caseIdx < analise.Targets.Count; caseIdx++)
            {
                var caseTarget = analise.Targets[caseIdx];

                // Copiar instrução que carrega o valor para teste
                if (analise.SwitchValue != null)
                {
                    var copiadaValor = CopiarInstrucao(analise.SwitchValue);
                    novasInstrucoes.Insert(offsetInsercao++, copiadaValor);
                }

                // ldc.i4 <case_value>
                novasInstrucoes.Insert(offsetInsercao++,
                    Instruction.Create(OpCodes.Ldc_I4, caseIdx));

                // ceq (comparação)
                novasInstrucoes.Insert(offsetInsercao++,
                    Instruction.Create(OpCodes.Ceq));

                // Se não é o último case, criar label para próximo teste
                if (caseIdx < analise.Targets.Count - 1)
                {
                    // brfalse <next_test> — pula para próximo teste se não casou
                    // A label será a próxima instrução de cópia de valor
                    var nextLabel = new Instruction(OpCodes.Nop);
                    novasInstrucoes.Insert(offsetInsercao++,
                        Instruction.Create(OpCodes.Brfalse_S, nextLabel));

                    // br <case_target>
                    novasInstrucoes.Insert(offsetInsercao++,
                        Instruction.Create(OpCodes.Br_S, caseTarget));

                    // Marcador para próximo teste
                    novasInstrucoes.Insert(offsetInsercao++, nextLabel);
                }
                else
                {
                    // Último case: brtrue <target>, caso contrário cai no fallthrough
                    novasInstrucoes.Insert(offsetInsercao++,
                        Instruction.Create(OpCodes.Brtrue_S, caseTarget));
                }
            }

            // Copiar tudo após o switch original
            for (int i = switchIdx + 1; i < instructions.Count; i++)
            {
                novasInstrucoes.Add(instructions[i]);
            }

            // Atualizar instruções do método
            instructions.Clear();
            foreach (var inst in novasInstrucoes)
            {
                instructions.Add(inst);
            }

            // Simplificar e otimizar branches
            metodo.Body.SimplifyBranches();
            metodo.Body.OptimizeBranches();
        }

        /// <summary>
        /// Copia uma instrução para reutilização
        /// Cria uma nova instrução com mesma semântica
        /// </summary>
        private Instruction CopiarInstrucao(Instruction instrucao)
        {
            if (instrucao.Operand == null)
            {
                return Instruction.Create(instrucao.OpCode);
            }

            // Para operandos simples (números, strings)
            if (instrucao.Operand is int intVal)
                return Instruction.Create(instrucao.OpCode, intVal);
            if (instrucao.Operand is long longVal)
                return Instruction.Create(instrucao.OpCode, longVal);
            if (instrucao.Operand is float floatVal)
                return Instruction.Create(instrucao.OpCode, floatVal);
            if (instrucao.Operand is double doubleVal)
                return Instruction.Create(instrucao.OpCode, doubleVal);
            if (instrucao.Operand is string strVal)
                return Instruction.Create(instrucao.OpCode, strVal);

            // Para operandos complexos (métodos, tipos, fields, etc),
            // apenas retornar a mesma instrução (reutilização)
            return instrucao;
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
