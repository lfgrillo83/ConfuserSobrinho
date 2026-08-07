using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using dnlib.DotNet;
using dnlib.DotNet.Emit;
using NucleoDarknet.Core;
using NucleoDarknet.Core.API;
using NucleoDarknet.Core.Logging;
using NucleoDarknet.Core.Protecoes;
using Xunit;

namespace NucleoDarknet.Tests
{
    /// <summary>
    /// Resultado da validação de um assembly gravado em disco.
    /// </summary>
    public class ResultadoValidacao
    {
        public int TiposLidos { get; set; }
        public int MetodosLidos { get; set; }
        public int CorposDecodificados { get; set; }
        public int InstrucoesDecodificadas { get; set; }
        public int MetodosComSwitch { get; set; }
        public List<string> Erros { get; } = new List<string>();

        public bool Valido => Erros.Count == 0;

        public override string ToString() =>
            $"tipos={TiposLidos} metodos={MetodosLidos} corpos={CorposDecodificados} " +
            $"instrucoes={InstrucoesDecodificadas} switches={MetodosComSwitch} erros={Erros.Count}";
    }

    /// <summary>
    /// Harness de round-trip para validar assemblies oscurecidos.
    ///
    /// Motivação: transformações de IL feitas apenas em memória NUNCA falham nos
    /// testes — a falha só aparece no Write() ou ao recarregar o assembly. Sem este
    /// harness é possível emitir IL inválido e ainda ver a suíte 100% verde.
    ///
    /// Estratégia de validação (não há ilverify/peverify neste ambiente):
    ///   1. Gravar o módulo em disco (exercita o ModuleWriter do dnlib)
    ///   2. Recarregar com dnlib a partir do arquivo gravado
    ///   3. Percorrer todo tipo/método forçando a decodificação do corpo IL
    ///   4. Tocar cada instrução (OpCode + Operand) para detectar IL malformado
    /// </summary>
    public static class ValidadorRoundTrip
    {
        /// <summary>
        /// Recarrega o assembly do disco e força a decodificação completa do IL.
        /// </summary>
        public static ResultadoValidacao Validar(string caminhoAssembly)
        {
            if (string.IsNullOrEmpty(caminhoAssembly))
                throw new ArgumentNullException(nameof(caminhoAssembly));

            var resultado = new ResultadoValidacao();

            if (!File.Exists(caminhoAssembly))
            {
                resultado.Erros.Add($"Arquivo não gerado: {caminhoAssembly}");
                return resultado;
            }

            if (new FileInfo(caminhoAssembly).Length == 0)
            {
                resultado.Erros.Add($"Arquivo vazio: {caminhoAssembly}");
                return resultado;
            }

            ModuleDefMD? modulo = null;
            try
            {
                modulo = ModuleDefMD.Load(caminhoAssembly, new ModuleContext(new AssemblyResolver()));
            }
            catch (Exception ex)
            {
                resultado.Erros.Add($"Falha ao recarregar módulo: {ex.GetType().Name}: {ex.Message}");
                return resultado;
            }

            try
            {
                foreach (var tipo in modulo.GetTypes())
                {
                    resultado.TiposLidos++;

                    // Tocar o nome força a leitura da string do heap de metadados
                    _ = tipo.Name?.String;

                    foreach (var metodo in tipo.Methods)
                    {
                        resultado.MetodosLidos++;
                        _ = metodo.Name?.String;

                        ValidarMetodo(metodo, resultado);
                    }
                }
            }
            catch (Exception ex)
            {
                resultado.Erros.Add($"Falha ao percorrer metadados: {ex.GetType().Name}: {ex.Message}");
            }
            finally
            {
                modulo.Dispose();
            }

            return resultado;
        }

        private static void ValidarMetodo(MethodDef metodo, ResultadoValidacao resultado)
        {
            if (!metodo.HasBody)
                return;

            try
            {
                var corpo = metodo.Body;
                if (corpo?.Instructions == null)
                    return;

                resultado.CorposDecodificados++;
                bool temSwitch = false;

                foreach (var instrucao in corpo.Instructions)
                {
                    resultado.InstrucoesDecodificadas++;

                    // Tocar OpCode e Operand força a resolução real do IL/tokens.
                    // IL malformado ou tokens quebrados estouram aqui.
                    var opcode = instrucao.OpCode;
                    _ = instrucao.Operand;

                    if (opcode.Code == Code.Switch)
                        temSwitch = true;
                }

                if (temSwitch)
                    resultado.MetodosComSwitch++;

                // Handlers de exceção precisam de offsets válidos — ponto clássico
                // de quebra quando se reescreve IL.
                foreach (var handler in corpo.ExceptionHandlers)
                {
                    _ = handler.TryStart;
                    _ = handler.TryEnd;
                    _ = handler.HandlerStart;
                    _ = handler.HandlerEnd;
                }
            }
            catch (Exception ex)
            {
                resultado.Erros.Add(
                    $"IL inválido em '{metodo.FullName}': {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    public class RoundTripTests : IDisposable
    {
        private readonly string _tempDir;
        private readonly ILoggerOscurecimento _logger;

        /// <summary>
        /// Fixture: NucleoDarknet.Core.dll — assembly real, pequeno (~42KB), com
        /// corpos de método reais. Já é construído pela solução, então não exige
        /// um projeto de fixture novo.
        /// </summary>
        private static string CaminhoFixture => typeof(MotorOscurecimento).Assembly.Location;

        public RoundTripTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), $"ConfuserSobrinho_RT_{Guid.NewGuid():N}");
            Directory.CreateDirectory(_tempDir);
            _logger = new LoggerConsole();
        }

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch { }
        }

        // ============ Sanidade do harness ============

        [Fact]
        public void Validador_FixtureOriginal_DeveSerValida()
        {
            // O fixture não-modificado precisa passar na validação, senão o
            // harness estaria reprovando tudo por construção.
            var resultado = ValidadorRoundTrip.Validar(CaminhoFixture);

            Assert.True(resultado.Valido,
                $"Fixture original inválida: {string.Join(" | ", resultado.Erros)}");
            Assert.True(resultado.TiposLidos > 0, "Nenhum tipo lido do fixture");
            Assert.True(resultado.CorposDecodificados > 0, "Nenhum corpo de método decodificado");
            Assert.True(resultado.InstrucoesDecodificadas > 0, "Nenhuma instrução decodificada");
        }

        [Fact]
        public void Validador_ArquivoInexistente_DeveReportarErro()
        {
            var resultado = ValidadorRoundTrip.Validar(Path.Combine(_tempDir, "nao_existe.dll"));

            Assert.False(resultado.Valido);
            Assert.NotEmpty(resultado.Erros);
        }

        [Fact]
        public void Validador_ArquivoCorrompido_DeveReportarErro()
        {
            // Garante que o validador realmente reprova lixo, em vez de
            // silenciosamente passar (teste do próprio detector).
            var caminhoLixo = Path.Combine(_tempDir, "corrompido.dll");
            File.WriteAllBytes(caminhoLixo, new byte[] { 0x4D, 0x5A, 0x00, 0x01, 0x02, 0x03 });

            var resultado = ValidadorRoundTrip.Validar(caminhoLixo);

            Assert.False(resultado.Valido);
            Assert.NotEmpty(resultado.Erros);
        }

        // ============ Round-trip: gravação sem proteções ============

        [Fact]
        public void RoundTrip_SemProtecoes_DeveGravarERecarregar()
        {
            // Baseline: o ModuleWriter do dnlib consegue reescrever o fixture
            // intocado? Se isto falhar, nenhum teste de proteção significa nada.
            var saida = Path.Combine(_tempDir, "baseline.dll");

            using (var loader = new AssemblyLoader())
            {
                var modulo = loader.Carregar(CaminhoFixture);
                loader.Salvar(modulo, saida);
            }

            var resultado = ValidadorRoundTrip.Validar(saida);

            Assert.True(resultado.Valido,
                $"Baseline round-trip falhou: {string.Join(" | ", resultado.Erros)}");
            Assert.True(resultado.CorposDecodificados > 0);
        }

        // ============ Round-trip: com proteções ============

        [Fact]
        public void RoundTrip_ComRenaming_DeveGravarERecarregar()
        {
            var saida = Path.Combine(_tempDir, "renamed.dll");

            using (var orquestrador = new OrquestradorProtecoes(_logger))
            {
                orquestrador.AplicarProtecoes(
                    CaminhoFixture,
                    new ProtecaoBase[] { new RenomingProtecao() },
                    saida);
            }

            var resultado = ValidadorRoundTrip.Validar(saida);

            Assert.True(resultado.Valido,
                $"Round-trip com Renaming falhou: {string.Join(" | ", resultado.Erros)}");
            Assert.True(resultado.CorposDecodificados > 0);
        }

        [Fact]
        public void RoundTrip_ComRenamingEControlFlow_DeveGravarERecarregar()
        {
            var saida = Path.Combine(_tempDir, "renamed_cf.dll");

            using (var orquestrador = new OrquestradorProtecoes(_logger))
            {
                orquestrador.AplicarProtecoes(
                    CaminhoFixture,
                    new ProtecaoBase[] { new RenomingProtecao(), new ControlFlowProtecao() },
                    saida);
            }

            var resultado = ValidadorRoundTrip.Validar(saida);

            Assert.True(resultado.Valido,
                $"Round-trip com Renaming+ControlFlow falhou: {string.Join(" | ", resultado.Erros)}");
            Assert.True(resultado.CorposDecodificados > 0);
        }

        [Fact]
        public void RoundTrip_FixtureContemSwitch_ParaTestesDeSwitchMangling()
        {
            // Pré-requisito da Semana 6: o fixture precisa conter switches reais,
            // senão FaseSwitchMangling não teria o que transformar.
            var resultado = ValidadorRoundTrip.Validar(CaminhoFixture);

            Assert.True(resultado.MetodosComSwitch > 0,
                "Fixture não contém nenhuma instrução switch — " +
                "FaseSwitchMangling precisaria de outro fixture");
        }
    }
}
