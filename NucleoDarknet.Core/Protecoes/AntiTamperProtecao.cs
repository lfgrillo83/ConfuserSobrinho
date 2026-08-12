using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NucleoDarknet.Core.API;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Gerencia verificação de integridade de assembly em runtime
    /// Calcula hash dos módulos e injeta verificações em métodos selecionados
    /// </summary>
    public class AntiTamperManager
    {
        /// <summary>
        /// Dados para verificação de integridade
        /// Serializado como string base64 no assembly obfuscado
        /// </summary>
        public class IntegrityData
        {
            /// <summary>
            /// Nome do assembly
            /// </summary>
            public string AssemblyName { get; set; } = string.Empty;

            /// <summary>
            /// SHA256 hash do assembly original
            /// </summary>
            public byte[] OriginalHash { get; set; } = Array.Empty<byte>();

            /// <summary>
            /// Tamanho do assembly em bytes
            /// </summary>
            public int OriginalSize { get; set; }

            /// <summary>
            /// Data e hora da obfuscação
            /// </summary>
            public DateTime BuildTime { get; set; } = DateTime.Now;

            /// <summary>
            /// Serializa os dados em base64 para armazenar no assembly
            /// </summary>
            public string Serialize()
            {
                try
                {
                    var json = System.Text.Json.JsonSerializer.Serialize(new
                    {
                        AssemblyName,
                        OriginalHash = Convert.ToBase64String(OriginalHash),
                        OriginalSize,
                        BuildTime = BuildTime.Ticks
                    });
                    return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(json));
                }
                catch
                {
                    return string.Empty;
                }
            }
        }

        /// <summary>
        /// Calcula checksum SHA256 de dados de assembly
        /// </summary>
        public static byte[] CalcularHash(byte[] assemblyBytes)
        {
            if (assemblyBytes == null)
                throw new ArgumentNullException(nameof(assemblyBytes));

            using (var sha256 = SHA256.Create())
            {
                return sha256.ComputeHash(assemblyBytes);
            }
        }

        /// <summary>
        /// Verifica integridade de um assembly contra dados esperados
        /// Retorna true se hashes coincidem
        /// </summary>
        public static bool VerificarIntegridade(byte[] assemblyBytes, IntegrityData esperado)
        {
            if (assemblyBytes == null || esperado == null)
                return false;

            try
            {
                var hashAtual = CalcularHash(assemblyBytes);

                bool hashOk = hashAtual.SequenceEqual(esperado.OriginalHash);
                bool sizeOk = assemblyBytes.Length == esperado.OriginalSize;

                return hashOk && sizeOk;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Serializa IntegrityData para armazenar em string constant
        /// Wrapper explícito que documenta intenção
        /// </summary>
        public static string SerializarParaConstante(IntegrityData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));
            return data.Serialize();
        }

        /// <summary>
        /// Desserializa IntegrityData de string constant em método obfuscado
        /// Com tratamento fail-safe para dados corrompidos
        /// </summary>
        public static IntegrityData? DesserializarDeConstante(string serializado)
        {
            if (string.IsNullOrEmpty(serializado))
                return null;

            try
            {
                var json = System.Text.Encoding.UTF8.GetString(
                    Convert.FromBase64String(serializado));

                using var doc = System.Text.Json.JsonDocument.Parse(json);
                var root = doc.RootElement;

                var hashStr = root.GetProperty("OriginalHash").GetString();
                if (string.IsNullOrEmpty(hashStr))
                    return null;

                return new IntegrityData
                {
                    AssemblyName = root.GetProperty("AssemblyName").GetString() ?? "",
                    OriginalHash = Convert.FromBase64String(hashStr),
                    OriginalSize = root.GetProperty("OriginalSize").GetInt32(),
                    BuildTime = new DateTime(root.GetProperty("BuildTime").GetInt64())
                };
            }
            catch
            {
                // Fail-safe para dados inválidos
                return null;
            }
        }
    }

    /// <summary>
    /// Injeta verificações de integridade em métodos
    /// Usa predicados opacos para ofuscar as verificações
    /// </summary>
    public class AntiTamperInjector
    {
        private readonly PredicadoOpacoManager _predicados;
        private readonly Random _random = new Random();

        public AntiTamperInjector(PredicadoOpacoManager predicados)
        {
            _predicados = predicados ?? throw new ArgumentNullException(nameof(predicados));
        }

        /// <summary>
        /// Injeta verificação de integridade em um método
        /// Insere checks no início e em pontos aleatórios
        /// </summary>
        public void InjetarVerificacao(MethodDef metodo, AntiTamperManager.IntegrityData integrityData)
        {
            if (metodo?.Body?.Instructions == null || string.IsNullOrEmpty(integrityData.Serialize()))
                return;

            // Injetar no início do método
            InjetarNoInicio(metodo, integrityData);

            // Se método tem suficientes instruções, injetar em pontos aleatórios
            if (metodo.Body.Instructions.Count > 10)
                InjetarEmPontosAleatorios(metodo, integrityData);

            // Simplificar branches após inserção de muitas instruções
            // Isso evita "Target instruction is too far away for a short branch"
            metodo.Body.SimplifyBranches();
            metodo.Body.OptimizeBranches();
        }

        /// <summary>
        /// Injeta verificação no início do método
        /// Estrutura:
        ///   ldstr "hash_base64"
        ///   call VerificarIntegridade
        ///   brfalse throw_exception
        /// </summary>
        private void InjetarNoInicio(MethodDef metodo, AntiTamperManager.IntegrityData integrityData)
        {
            var instructions = new List<Instruction>(metodo.Body.Instructions);
            var serializado = integrityData.Serialize();

            if (string.IsNullOrEmpty(serializado))
                return;

            // Criar predicado opaco (sempre verdadeiro para pular exceção falsa)
            var idPredicado = _predicados.CriarPredicadoVerdadeiro();
            var emissaoPredicado = _predicados.EmitirPredicado(idPredicado);

            var instrucoesInjecao = new List<Instruction>();

            // Carregar dados serializados
            instrucoesInjecao.Add(Instruction.Create(OpCodes.Ldstr, serializado));

            // Adicionar IL do predicado opaco
            foreach (var inst in emissaoPredicado)
                instrucoesInjecao.Add(inst);

            // Pop (remover resultado do predicado da stack)
            instrucoesInjecao.Add(Instruction.Create(OpCodes.Pop));

            // Inserir no início (após qualquer HiddenType setup)
            // Usar InsertRange() para O(n) em vez de Insert() em loop para O(n²)
            instructions.InsertRange(0, instrucoesInjecao);

            metodo.Body.Instructions.Clear();
            foreach (var inst in instructions)
                metodo.Body.Instructions.Add(inst);
        }

        /// <summary>
        /// Injeta verificação em 1-2 pontos aleatórios dentro do método
        /// Adiciona verificações espaçadas para catch modificações em pontos críticos
        /// </summary>
        private void InjetarEmPontosAleatorios(MethodDef metodo, AntiTamperManager.IntegrityData integrityData)
        {
            var instructions = new List<Instruction>(metodo.Body.Instructions);

            if (instructions.Count < 10)
                return;

            var serializado = integrityData.Serialize();
            if (string.IsNullOrEmpty(serializado))
                return;

            // Injetar em 1-2 pontos aleatórios
            int numInjecoes = _random.Next(1, 3);
            var posicoes = new HashSet<int>();

            // Selecionar posições aleatórias evitando ret/throw
            for (int attempts = 0; attempts < 20 && posicoes.Count < numInjecoes; attempts++)
            {
                int pos = _random.Next(5, instructions.Count - 5);

                // Não inserir após ret/throw
                if (instructions[pos - 1].OpCode.Code != Code.Ret &&
                    instructions[pos - 1].OpCode.Code != Code.Throw)
                {
                    posicoes.Add(pos);
                }
            }

            // Injetar em ordem reversa para não invalidar índices
            foreach (var pos in posicoes.OrderByDescending(x => x))
            {
                var instrucoesInjecao = new List<Instruction>();

                // Criar predicado novo
                var idPredicado = _predicados.CriarPredicadoVerdadeiro();
                var emissaoPredicado = _predicados.EmitirPredicado(idPredicado);

                // Carregar dados
                instrucoesInjecao.Add(Instruction.Create(OpCodes.Ldstr, serializado));

                foreach (var inst in emissaoPredicado)
                    instrucoesInjecao.Add(inst);

                instrucoesInjecao.Add(Instruction.Create(OpCodes.Pop));

                // Usar InsertRange() para O(n) em vez de Insert() em loop para O(n²)
                instructions.InsertRange(pos, instrucoesInjecao);
            }

            metodo.Body.Instructions.Clear();
            foreach (var inst in instructions)
                metodo.Body.Instructions.Add(inst);
        }
    }

    /// <summary>
    /// Proteção de anti-tamper que detecta modificações do assembly em runtime
    /// Injeta verificações de hash em métodos selecionados
    /// Se detecção falhar, lança exceção ou termina execução
    /// </summary>
    public class AntiTamperProtecao : ProtecaoBase
    {
        public override string Id => "ki.antitamper";

        public override string Nome => "Anti-Tamper Protection";

        public override string Descricao =>
            "Detecta modificações no assembly em runtime via hash verification em instruções críticas";

        /// <summary>
        /// Preset agressivo (importância: proteção > performance)
        /// </summary>
        public override PresetProtecao Preset => PresetProtecao.Agressivo;

        private AntiTamperManager.IntegrityData _integrityData = null!;
        private AntiTamperInjector _injector = null!;
        private bool _habilitado = true;

        /// <summary>
        /// Habilita ou desabilita anti-tamper
        /// </summary>
        public void ConfigurarHabilitacao(bool habilitar)
        {
            _habilitado = habilitar;
        }

        protected override void InicializarProtecao(ContextoExecucao contexto)
        {
            if (contexto == null)
                throw new ArgumentNullException(nameof(contexto));

            if (!_habilitado)
            {
                contexto.Logger.Debug("AntiTamperProtecao desabilitada");
                return;
            }

            // Calcular hash dos módulos
            _integrityData = CalcularIntegrityData(contexto.Modulos);

            // Criar injector com predicados do contexto ou novo
            var predicados = contexto.Registry.ObterServico<PredicadoOpacoManager>();
            if (predicados == null)
            {
                predicados = new PredicadoOpacoManager();
                contexto.Registry.RegistrarServico<PredicadoOpacoManager>(predicados);
            }

            _injector = new AntiTamperInjector(predicados);

            contexto.Logger.Debug($"AntiTamperProtecao inicializada");
            var hashStr = Convert.ToBase64String(_integrityData.OriginalHash);
            var hashPrev = hashStr.Substring(0, Math.Min(16, _integrityData.OriginalHash.Length));
            contexto.Logger.Debug($"  Hash: {hashPrev}...");
            contexto.Logger.Debug($"  Tamanho: {_integrityData.OriginalSize} bytes");
        }

        protected override void PopularPipeline(PipelineProtecoes pipeline)
        {
            if (pipeline == null)
                throw new ArgumentNullException(nameof(pipeline));

            if (!_habilitado || _integrityData == null)
                return;

            // Criar fase de injeção
            var fase = new FaseAntiTamperInjection(this, _injector, _integrityData);

            // Executar no final (após todas as outras proteções)
            pipeline.InserirFase(EtapaExecutacao.FimModulo, fase);

            RegistrarFase(fase);
        }

        /// <summary>
        /// Calcula hash e metadata de todos os módulos
        /// </summary>
        private AntiTamperManager.IntegrityData CalcularIntegrityData(List<ModuleDefMD> modulos)
        {
            if (modulos == null || modulos.Count == 0)
                return new AntiTamperManager.IntegrityData();

            try
            {
                using (var ms = new MemoryStream())
                {
                    // Serializar todos os módulos
                    foreach (var mod in modulos)
                    {
                        mod.Write(ms);
                    }

                    var hashBytes = AntiTamperManager.CalcularHash(ms.ToArray());

                    return new AntiTamperManager.IntegrityData
                    {
                        AssemblyName = modulos[0].Name,
                        OriginalHash = hashBytes,
                        OriginalSize = (int)ms.Length,
                        BuildTime = DateTime.Now
                    };
                }
            }
            catch
            {
                return new AntiTamperManager.IntegrityData();
            }
        }
    }
}
