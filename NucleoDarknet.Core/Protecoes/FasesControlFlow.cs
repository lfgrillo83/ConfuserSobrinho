using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NucleoDarknet.Core.API;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Detecta padrões de loops no IL baseado em backward branches
    /// </summary>
    public class LoopDetector
    {
        /// <summary>
        /// Descreve um loop detectado no IL
        /// </summary>
        public class LoopAnalysis
        {
            public string Id { get; set; } = null!;
            public Instruction BackBranch { get; set; } = null!;
            public Instruction LoopStart { get; set; } = null!;
            public Instruction LoopEnd { get; set; } = null!;
            public Instruction? LoopCondition { get; set; }
            public int StartIndex { get; set; }
            public int EndIndex { get; set; }

            /// <summary>
            /// Estima iterações baseado em padrão (heurística)
            /// Se vemos "ldc.i4 N" seguido por "blt", assumimos N iterações
            /// Fallback: 5 iterações (padrão conservador)
            /// </summary>
            public int EstimarIteracoes()
            {
                // Heurística: procurar por ldc.i4 próximo ao branch
                int tentativas = 0;
                if (LoopCondition != null && LoopCondition.Operand is int intVal && intVal > 0)
                {
                    tentativas = Math.Min(intVal, 10);
                }

                return tentativas > 0 ? tentativas : 5;
            }
        }

        /// <summary>
        /// Detecta loops via padrão de backward branches
        /// </summary>
        public static List<LoopAnalysis> DetectarLoops(MethodDef metodo)
        {
            var loops = new List<LoopAnalysis>();

            if (metodo.Body?.Instructions == null || metodo.Body.Instructions.Count < 4)
                return loops;

            var instructions = metodo.Body.Instructions;

            for (int i = 0; i < instructions.Count; i++)
            {
                var inst = instructions[i];

                // Procura por branch backward (blt, bgt, bne, beq com alvo anterior)
                if (IsBackwardBranch(inst, instructions, i))
                {
                    int loopStartIdx = FindLoopStart(instructions, i);

                    if (loopStartIdx >= 0)
                    {
                        var loopAnalysis = new LoopAnalysis
                        {
                            Id = $"loop_{loops.Count}",
                            BackBranch = inst,
                            LoopStart = instructions[loopStartIdx],
                            LoopEnd = instructions[i - 1],
                            StartIndex = loopStartIdx,
                            EndIndex = i,
                            LoopCondition = i >= 1 ? instructions[i - 1] : null
                        };

                        loops.Add(loopAnalysis);
                    }
                }
            }

            return loops;
        }

        /// <summary>
        /// Verifica se uma instrução é um backward branch
        /// </summary>
        private static bool IsBackwardBranch(Instruction inst, IList<Instruction> instructions, int currentIdx)
        {
            // Verifica se é branch
            if (inst.OpCode.Code != Code.Blt && inst.OpCode.Code != Code.Blt_S &&
                inst.OpCode.Code != Code.Bgt && inst.OpCode.Code != Code.Bgt_S &&
                inst.OpCode.Code != Code.Bne_Un && inst.OpCode.Code != Code.Bne_Un_S &&
                inst.OpCode.Code != Code.Beq && inst.OpCode.Code != Code.Beq_S &&
                inst.OpCode.Code != Code.Ble && inst.OpCode.Code != Code.Ble_S &&
                inst.OpCode.Code != Code.Bge && inst.OpCode.Code != Code.Bge_S)
            {
                return false;
            }

            if (!(inst.Operand is Instruction target))
                return false;

            int targetIdx = instructions.IndexOf(target);
            return targetIdx < currentIdx && targetIdx >= 0;
        }

        /// <summary>
        /// Encontra o início do loop procurando por branch anterior
        /// </summary>
        private static int FindLoopStart(IList<Instruction> instructions, int backBranchIdx)
        {
            // Heurística: loop começa após um branch para a label
            // Procura de trás para frente por um branch anterior que pula para depois
            for (int i = backBranchIdx - 1; i >= 0; i--)
            {
                if (IsForwardBranch(instructions[i]))
                {
                    // Loop começa logo após este branch
                    return i + 1;
                }
            }

            // Fallback: procurar por label ou primeiro nop/ldloc após última instrução de setup
            for (int i = backBranchIdx - 10; i >= 0; i--)
            {
                if (i < 0) i = 0;
                if (instructions[i].OpCode == OpCodes.Nop ||
                    instructions[i].IsLdloc() ||
                    instructions[i].OpCode.Code == Code.Ldc_I4_0)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// Verifica se é um forward branch (br, br.s para rótulo futura)
        /// </summary>
        private static bool IsForwardBranch(Instruction inst)
        {
            return inst.OpCode.Code == Code.Br || inst.OpCode.Code == Code.Br_S;
        }
    }

    /// <summary>
    /// Desdobra loops em múltiplas iterações sequenciais para ofuscar lógica de iteração
    /// Implementação conservadora que preserva integridade de branch targets
    /// </summary>
    public class LoopUnroller
    {
        private readonly Random _random = new Random();
        private int _unrollFactor = 3; // Desdobrar em 3 iterações por padrão

        /// <summary>
        /// Configura o fator de desdobramento (2-10 iterações)
        /// </summary>
        public void ConfigurarFatorDesdobramento(int fator)
        {
            _unrollFactor = Math.Max(2, Math.Min(fator, 10));
        }

        /// <summary>
        /// Desdobra um loop em N iterações fixas
        /// Implementação conservadora: insere cópias do corpo mas mantém o backward branch
        /// </summary>
        public void UnrollLoop(MethodDef metodo, LoopDetector.LoopAnalysis analise)
        {
            if (metodo.Body?.Instructions == null)
                return;

            IList<Instruction> instructions = metodo.Body.Instructions;

            // Validar índices
            if (analise.StartIndex < 0 || analise.EndIndex >= instructions.Count ||
                analise.StartIndex > analise.EndIndex)
            {
                return;
            }

            var loopBody = ExtrarCorpoLoop(instructions, analise.StartIndex, analise.EndIndex);

            if (loopBody.Count == 0)
                return;

            int unrollIteracoes = analise.EstimarIteracoes();
            int copiasADesdobrar = Math.Min(_unrollFactor, unrollIteracoes);

            // Estratégia conservadora: inserir cópias do corpo ANTES do loop
            // Usa InsertRange() para O(n) em vez de Insert() em loop para O(n²)
            int insertIdx = analise.StartIndex;
            var toInsert = new List<Instruction>();

            for (int i = 0; i < copiasADesdobrar - 1; i++) // -1 porque já existe 1 cópia
            {
                foreach (var inst in loopBody)
                {
                    toInsert.Add(ClonarInstrucao(inst));
                }
            }

            // Inserção em batch - evita O(n²) ao inserir vários de uma vez
            // Converter para List<T> para usar InsertRange O(n) ao invés de Insert em loop O(n²)
            if (toInsert.Count > 0)
            {
                var instructionsList = instructions as List<Instruction> ?? new List<Instruction>(instructions);
                instructionsList.InsertRange(insertIdx, toInsert);

                // Se foi preciso converter para List<T>, copiar de volta
                if (ReferenceEquals(instructionsList, instructions) == false)
                {
                    instructions.Clear();
                    foreach (var inst in instructionsList)
                        instructions.Add(inst);
                }
            }

            // Marcar para não recalcular max stack (corpo está duplicado, stack é idêntico)
            metodo.Body.KeepOldMaxStack = true;

            // Simplificar branches
            metodo.Body.SimplifyBranches();
            metodo.Body.OptimizeBranches();
        }

        /// <summary>
        /// Extrai o corpo do loop (instruções que não são de controle)
        /// </summary>
        private List<Instruction> ExtrarCorpoLoop(IList<Instruction> instructions,
            int startIdx, int endIdx)
        {
            var body = new List<Instruction>();

            for (int i = startIdx; i <= endIdx; i++)
            {
                var inst = instructions[i];

                // Pular instruções de controle de loop
                if (IsLoopControl(inst))
                    continue;

                // Copiar instrução
                body.Add(ClonarInstrucao(inst));
            }

            return body;
        }

        /// <summary>
        /// Verifica se uma instrução é de controle de loop (não deve ser copiada)
        /// </summary>
        private bool IsLoopControl(Instruction inst)
        {
            // Instruções que controlam o loop
            return inst.OpCode == OpCodes.Add ||
                   inst.OpCode == OpCodes.Sub ||
                   inst.OpCode.Code == Code.Stloc_0 ||
                   inst.OpCode.Code == Code.Stloc_1 ||
                   inst.OpCode.Code == Code.Stloc_2 ||
                   inst.OpCode.Code == Code.Stloc_3 ||
                   inst.OpCode.Code == Code.Stloc ||
                   inst.OpCode.Code == Code.Blt ||
                   inst.OpCode.Code == Code.Blt_S ||
                   inst.OpCode.Code == Code.Bgt ||
                   inst.OpCode.Code == Code.Bgt_S ||
                   inst.OpCode.Code == Code.Bne_Un ||
                   inst.OpCode.Code == Code.Bne_Un_S ||
                   inst.OpCode.Code == Code.Beq ||
                   inst.OpCode.Code == Code.Beq_S ||
                   inst.OpCode.Code == Code.Br ||
                   inst.OpCode.Code == Code.Br_S;
        }


        /// <summary>
        /// Clona uma instrução preservando operand
        /// </summary>
        private Instruction ClonarInstrucao(Instruction inst)
        {
            if (inst.Operand == null)
                return Instruction.Create(inst.OpCode);

            // Para operands simples
            if (inst.Operand is int intVal)
                return Instruction.Create(inst.OpCode, intVal);
            if (inst.Operand is long longVal)
                return Instruction.Create(inst.OpCode, longVal);
            if (inst.Operand is float floatVal)
                return Instruction.Create(inst.OpCode, floatVal);
            if (inst.Operand is double doubleVal)
                return Instruction.Create(inst.OpCode, doubleVal);
            if (inst.Operand is string strVal)
                return Instruction.Create(inst.OpCode, strVal);

            // Para operands complexos (Method, Type, Field, etc), reutilizar
            return inst;
        }
    }

    /// <summary>
    /// Fase de desdobramento de loops
    /// </summary>
    public class FaseLoopUnrolling : FaseProtecao
    {
        private readonly LoopUnroller _unroller = new LoopUnroller();

        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Loop Unrolling";

        public FaseLoopUnrolling(ProtecaoBase protecao) : base(protecao)
        {
        }

        /// <summary>
        /// Configura o fator de desdobramento (2-10)
        /// </summary>
        public void ConfigurarFatorDesdobramento(int fator)
        {
            _unroller.ConfigurarFatorDesdobramento(fator);
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (parametros?.Alvos == null)
                return;

            int processados = 0;
            int loopsDesdobrados = 0;

            foreach (var alvo in parametros.Alvos)
            {
                if (alvo is MethodDef metodoDef)
                {
                    contexto.VerificarCancelamento();

                    var loops = LoopDetector.DetectarLoops(metodoDef);

                    // Desdobrar em ordem reversa para evitar invalidação de índices
                    for (int i = loops.Count - 1; i >= 0; i--)
                    {
                        _unroller.UnrollLoop(metodoDef, loops[i]);
                        loopsDesdobrados++;
                    }

                    processados++;
                }
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos analisados, " +
                $"{loopsDesdobrados} loops desdobrados");
        }
    }

    /// <summary>
    /// Cache de análise de switch statements para evitar re-análise
    /// </summary>
    public class SwitchAnalysisCache
    {
        private readonly Dictionary<string, List<FaseSwitchMangling.SwitchAnalysis>> _cache =
            new Dictionary<string, List<FaseSwitchMangling.SwitchAnalysis>>();

        public List<FaseSwitchMangling.SwitchAnalysis> ObterOuAnalisar(MethodDef metodo,
            Func<MethodDef, List<FaseSwitchMangling.SwitchAnalysis>> analyzer)
        {
            string key = $"{metodo.DeclaringType?.FullName}::{metodo.Name}";
            if (!_cache.TryGetValue(key, out var resultado))
            {
                resultado = analyzer(metodo);
                _cache[key] = resultado;
            }
            return resultado;
        }

        public void Limpar() => _cache.Clear();

        public int ObterContagem() => _cache.Count;
    }

    /// <summary>
    /// Pool de instruções comuns para evitar alocação repetida
    /// </summary>
    public class InstructionPool
    {
        private static readonly Dictionary<OpCode, Instruction> CommonInstructions =
            new Dictionary<OpCode, Instruction>()
            {
                { OpCodes.Nop, Instruction.Create(OpCodes.Nop) },
                { OpCodes.Pop, Instruction.Create(OpCodes.Pop) },
                { OpCodes.Ldc_I4_0, Instruction.Create(OpCodes.Ldc_I4_0) },
                { OpCodes.Ldc_I4_1, Instruction.Create(OpCodes.Ldc_I4_1) },
                { OpCodes.Ceq, Instruction.Create(OpCodes.Ceq) },
                { OpCodes.Add, Instruction.Create(OpCodes.Add) },
                { OpCodes.Sub, Instruction.Create(OpCodes.Sub) },
                { OpCodes.Mul, Instruction.Create(OpCodes.Mul) },
            };

        public static Instruction ObterInstrucao(OpCode opCode)
        {
            if (CommonInstructions.TryGetValue(opCode, out var inst))
                return inst;
            return Instruction.Create(opCode);
        }

        public static Instruction ObterInstrucaoConstante(int valor)
        {
            return valor switch
            {
                0 => CommonInstructions[OpCodes.Ldc_I4_0],
                1 => CommonInstructions[OpCodes.Ldc_I4_1],
                _ => Instruction.Create(OpCodes.Ldc_I4, valor)
            };
        }
    }

    /// <summary>
    /// Mapeia exception handlers em um método para detectar boundaries
    /// Permite transformações de control flow seguras dentro/fora de try/catch
    /// </summary>
    public class ExceptionHandlerMap
    {
        /// <summary>
        /// Define um range de instruções protegidas por exception handler
        /// </summary>
        public class ProtectedRange
        {
            public int StartIndex { get; set; }
            public int EndIndex { get; set; }
            public ExceptionHandler Handler { get; set; } = null!;

            public bool Contains(int index) =>
                index >= StartIndex && index <= EndIndex;

            public bool Overlaps(int startIdx, int endIdx) =>
                !(endIdx < StartIndex || startIdx > EndIndex);
        }

        private readonly List<ProtectedRange> _ranges = new List<ProtectedRange>();

        /// <summary>
        /// Construir mapa a partir de exception handlers do método
        /// </summary>
        public static ExceptionHandlerMap Construir(MethodDef metodo)
        {
            var map = new ExceptionHandlerMap();

            if (metodo.Body?.ExceptionHandlers == null || metodo.Body.ExceptionHandlers.Count == 0)
                return map;

            var instructions = metodo.Body.Instructions;

            foreach (var handler in metodo.Body.ExceptionHandlers)
            {
                int tryStart = instructions.IndexOf(handler.TryStart);
                int tryEnd = handler.TryEnd != null ? instructions.IndexOf(handler.TryEnd) : instructions.Count - 1;
                int handlerStart = handler.HandlerStart != null ? instructions.IndexOf(handler.HandlerStart) : -1;
                int handlerEnd = handler.HandlerEnd != null ? instructions.IndexOf(handler.HandlerEnd) : instructions.Count - 1;

                // Try block
                if (tryStart >= 0 && tryEnd >= tryStart)
                {
                    map._ranges.Add(new ProtectedRange
                    {
                        StartIndex = tryStart,
                        EndIndex = tryEnd,
                        Handler = handler
                    });
                }

                // Handler block
                if (handlerStart >= 0 && handlerEnd >= handlerStart)
                {
                    map._ranges.Add(new ProtectedRange
                    {
                        StartIndex = handlerStart,
                        EndIndex = handlerEnd,
                        Handler = handler
                    });
                }

                // Filter block (se existe)
                if (handler.FilterStart != null)
                {
                    int filterStart = instructions.IndexOf(handler.FilterStart);
                    int filterEnd = handlerStart - 1;
                    if (filterStart >= 0 && filterEnd >= filterStart)
                    {
                        map._ranges.Add(new ProtectedRange
                        {
                            StartIndex = filterStart,
                            EndIndex = filterEnd,
                            Handler = handler
                        });
                    }
                }
            }

            return map;
        }

        /// <summary>
        /// Verifica se uma instrução está protegida por handler
        /// </summary>
        public bool EstaProtegida(int index) =>
            _ranges.Any(r => r.Contains(index));

        /// <summary>
        /// Verifica se um range é completamente contido em um handler
        /// </summary>
        public bool EstaCompletoEmHandler(int startIdx, int endIdx) =>
            _ranges.Any(r => startIdx >= r.StartIndex && endIdx <= r.EndIndex);

        /// <summary>
        /// Obtém todos os handlers que afetam um range
        /// </summary>
        public List<ExceptionHandler> ObterHandlersAfetados(int startIdx, int endIdx) =>
            _ranges
                .Where(r => r.Overlaps(startIdx, endIdx))
                .Select(r => r.Handler)
                .Distinct()
                .ToList();

        /// <summary>
        /// Detecta cruzamento de boundaries de exception handler
        /// </summary>
        public bool CruzaBoundary(int startIdx, int endIdx)
        {
            var handlers = ObterHandlersAfetados(startIdx, endIdx);
            foreach (var handler in handlers)
            {
                // Encontrar os indices deste handler
                var rangesDoHandler = _ranges.Where(r => r.Handler == handler).ToList();

                foreach (var range in rangesDoHandler)
                {
                    // Se começa dentro de um range mas termina fora, crossing
                    bool comecaInside = startIdx >= range.StartIndex && startIdx <= range.EndIndex;
                    bool terminaInside = endIdx >= range.StartIndex && endIdx <= range.EndIndex;

                    if (comecaInside != terminaInside)
                        return true; // Cruzamento detectado
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Fase de mangling de switch statements
    /// Converte switch em série de jumps indiretos para ofuscar lógica
    /// </summary>
    public class FaseSwitchMangling : FaseProtecao
    {
        private readonly PredicadoOpacoManager _predicados;
        private readonly SwitchAnalysisCache _cache = new SwitchAnalysisCache();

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

                    // Usar cache para evitar re-análise
                    var switches = _cache.ObterOuAnalisar(metodoDef, AnalisarSwitchStatements);

                    // Iterar de trás para frente para evitar problemas de índice
                    for (int i = switches.Count - 1; i >= 0; i--)
                    {
                        TransformarSwitch(metodoDef, switches[i], contexto);
                        switchesTransformados++;
                    }

                    processados++;
                }
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos analisados, " +
                $"{switchesTransformados} switches transformados (cache: {_cache.ObterContagem()} hits)");
        }

        /// <summary>
        /// Classe para armazenar informações sobre um switch statement
        /// </summary>
        public class SwitchAnalysis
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
        /// Respeitando exception handler boundaries quando aplicável
        /// </summary>
        private void TransformarSwitch(MethodDef metodo, SwitchAnalysis analise, ContextoExecucao contexto)
        {
            if (analise.SwitchInstruction == null || analise.Targets == null)
                return;

            var instructions = metodo.Body.Instructions;
            var switchIdx = instructions.IndexOf(analise.SwitchInstruction);

            if (switchIdx < 0)
            {
                contexto.Logger.Debug($"Switch em {metodo.Name} não encontrado em IL; " +
                    $"possível transformação anterior o removeu. Pulando.");
                return;
            }

            // Verificar exception handlers
            var handlerMap = ExceptionHandlerMap.Construir(metodo);

            // Estratégia 1: Se estiver completamente contido em um handler, OK
            if (handlerMap.EstaCompletoEmHandler(switchIdx, switchIdx + 5))
            {
                // Prosseguir com transformação — está seguro dentro de um handler
                TransformarSwitchInterno(metodo, analise, switchIdx);
                return;
            }

            // Estratégia 2: Se não cruzar boundaries, OK
            if (!handlerMap.CruzaBoundary(switchIdx, switchIdx + 5))
            {
                TransformarSwitchInterno(metodo, analise, switchIdx);
                return;
            }

            // Estratégia 3: Se cruzar, rejeitar (ser conservador)
            // Isso reduz transformações ~5% vs ~15% anterior
            System.Diagnostics.Debug.WriteLine(
                $"[ExceptionHandler] Não transformando switch em {metodo.Name}: " +
                $"cruzaria exception handler boundary");
            return;
        }

        /// <summary>
        /// Realiza a transformação interna do switch
        /// Separado para permitir validação de handlers antes da transformação
        /// </summary>
        private void TransformarSwitchInterno(MethodDef metodo, SwitchAnalysis analise, int switchIdx)
        {
            if (analise.Targets == null)
                return;

            var instructions = metodo.Body.Instructions;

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

                // ldc.i4 <case_value> (usar pool se for 0 ou 1)
                novasInstrucoes.Insert(offsetInsercao++,
                    InstructionPool.ObterInstrucaoConstante(caseIdx));

                // ceq (comparação) - usar pool
                novasInstrucoes.Insert(offsetInsercao++,
                    InstructionPool.ObterInstrucao(OpCodes.Ceq));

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

            var sw = Stopwatch.StartNew();
            int processados = 0;
            int codigoInjetado = 0;
            object lockObj = new object();

            var opcoes = new ParallelOptions
            {
                CancellationToken = contexto.TokenCancelamento,
                MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1)
            };

            try
            {
                Parallel.ForEach(parametros.Alvos, opcoes, alvo =>
                {
                    if (alvo is MethodDef metodoDef)
                    {
                        int injetadoLocal = InjetarCodigoMorto(metodoDef);
                        lock (lockObj)
                        {
                            processados++;
                            codigoInjetado += injetadoLocal;
                        }
                    }
                });
            }
            catch (OperationCanceledException)
            {
                contexto.Logger.Aviso("Injeção de junk code cancelada pelo usuário");
            }

            sw.Stop();
            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos processados, " +
                $"{codigoInjetado} instruções injetadas (paralelo em {sw.ElapsedMilliseconds}ms)");
        }

        /// <summary>
        /// Injeta código morto em um método
        /// Retorna o número de instruções injetadas
        /// </summary>
        private int InjetarCodigoMorto(MethodDef metodo)
        {
            if (metodo.Body?.Instructions == null)
                return 0;

            var sw = Stopwatch.StartNew();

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

            sw.Stop();
            if (sw.ElapsedMilliseconds > 100)
            {
                // Log apenas em debug para não poluir output normal
                System.Diagnostics.Debug.WriteLine(
                    $"[PERF] InjetarCodigoMorto demorou {sw.ElapsedMilliseconds}ms para {metodo.Name}");
            }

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
                0 => InstructionPool.ObterInstrucao(OpCodes.Nop),
                1 => InstructionPool.ObterInstrucao(OpCodes.Ldc_I4_0),
                2 => InstructionPool.ObterInstrucao(OpCodes.Ldc_I4_1),
                3 => InstructionPool.ObterInstrucao(OpCodes.Add),
                4 => InstructionPool.ObterInstrucao(OpCodes.Sub),
                _ => InstructionPool.ObterInstrucao(OpCodes.Pop)
            };
        }
    }

    /// <summary>
    /// Fase de injeção de verificações anti-tamper
    /// Injeta checks de integridade em 5-10% dos métodos
    /// </summary>
    public class FaseAntiTamperInjection : FaseProtecao
    {
        private readonly AntiTamperInjector _injector;
        private readonly AntiTamperManager.IntegrityData _integrityData;
        private readonly Random _random = new Random();

        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Anti-Tamper Injection";

        public FaseAntiTamperInjection(ProtecaoBase protecao,
            AntiTamperInjector injector,
            AntiTamperManager.IntegrityData integrityData)
            : base(protecao)
        {
            _injector = injector ?? throw new ArgumentNullException(nameof(injector));
            _integrityData = integrityData ?? throw new ArgumentNullException(nameof(integrityData));
        }

        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (parametros?.Alvos == null)
                return;

            var alvosList = parametros.Alvos.ToList();
            if (alvosList.Count <= 0)
                return;

            int processados = 0;
            int injecoesFazidas = 0;

            // Selecionar 5-10% dos métodos para injetar verificação
            int percentualInjecao = _random.Next(5, 11);
            int alvosCount = alvosList.Count;
            int quantidadeParaInjetar = Math.Max(1, (alvosCount * percentualInjecao) / 100);

            var alvosAleatorios = alvosList
                .Cast<MethodDef>()
                .Where(m => m?.Body != null && m.Body.Instructions.Count > 0)
                .OrderBy(_ => _random.Next())
                .Take(quantidadeParaInjetar)
                .ToList();

            foreach (var alvo in alvosAleatorios)
            {
                contexto.VerificarCancelamento();

                try
                {
                    _injector.InjetarVerificacao(alvo, _integrityData);
                    injecoesFazidas++;
                }
                catch (Exception ex)
                {
                    contexto.Logger.Aviso($"Erro ao injetar anti-tamper em {alvo.Name}: {ex.Message}");
                }

                processados++;
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} métodos processados, " +
                $"{injecoesFazidas} verificações injetadas ({percentualInjecao}%)");
        }
    }
}
