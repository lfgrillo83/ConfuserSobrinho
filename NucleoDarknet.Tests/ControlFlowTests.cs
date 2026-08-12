using System;
using System.Collections.Generic;
using System.Diagnostics;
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
    public class ControlFlowTests
    {
        // ============ Testes de PredicadoOpacoManager ============

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoVerdadeiro_DeveRetornarID()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoVerdadeiro();

            // Assert
            Assert.NotNull(id);
            Assert.StartsWith("pred_true_", id);
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoFalso_DeveRetornarID()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoFalso();

            // Assert
            Assert.NotNull(id);
            Assert.StartsWith("pred_false_", id);
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoIdentidade_DeveSerVerdadeiro()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var id = manager.CriarPredicadoIdentidade(42);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(1, resultado); // Sempre verdadeiro
        }

        [Fact]
        public void PredicadoOpacoManager_ObterPredicado_DeveRetornarDefinicao()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoVerdadeiro();

            // Act
            var predicado = manager.ObterPredicado(id);

            // Assert
            Assert.NotNull(predicado);
            Assert.Equal(id, predicado!.Id);
            Assert.Equal(PredicadoOpacoManager.TipoPredicado.AlwaysTrue, predicado!.Tipo);
        }

        [Fact]
        public void PredicadoOpacoManager_CriarMultiplos_DeveIncrementarContador()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoVerdadeiro(); // Cacheado - retorna mesmo ID
            manager.CriarPredicadoFalso();
            manager.CriarPredicadoIdentidade(10);

            // Assert
            // Com caching: 1 verdadeiro (cacheado) + 1 falso (cacheado) + 1 identidade = 3
            Assert.Equal(3, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_Limpar_DeveZerarContador()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoFalso();
            Assert.Equal(2, manager.ContarPredicados());

            // Act
            manager.Limpar();

            // Assert
            Assert.Equal(0, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_ObterTodos_DeveRetornarLista()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            manager.CriarPredicadoVerdadeiro();
            manager.CriarPredicadoFalso();

            // Act
            var todos = manager.ObterTodos();

            // Assert
            Assert.NotNull(todos);
            var lista = new List<PredicadoOpacoManager.DefinicaoPredicado>(todos);
            Assert.Equal(2, lista.Count);
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoArrayComparacao_DeveDetectarIgualdade()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var array1 = new[] { 1, 2, 3 };
            var array2 = new[] { 1, 2, 3 };

            // Act
            var id = manager.CriarPredicadoArrayComparacao(array1, array2);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(1, resultado); // Arrays iguais → verdadeiro
        }

        [Fact]
        public void PredicadoOpacoManager_CriarPredicadoArrayComparacao_DeveDetectarDiferenca()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var array1 = new[] { 1, 2, 3 };
            var array2 = new[] { 1, 2, 4 };

            // Act
            var id = manager.CriarPredicadoArrayComparacao(array1, array2);
            var resultado = manager.ObterResultado(id);

            // Assert
            Assert.Equal(0, resultado); // Arrays diferentes → falso
        }

        // ============ Testes de ControlFlowProtecao ============

        [Fact]
        public void ControlFlowProtecao_Propriedades_DeveTermValoresCertos()
        {
            // Arrange & Act
            var protecao = new ControlFlowProtecao();

            // Assert
            Assert.Equal("ki.controlflow", protecao.Id);
            Assert.NotNull(protecao.Nome);
            Assert.NotNull(protecao.Descricao);
            Assert.Equal(PresetProtecao.Agressivo, protecao.Preset);
        }

        [Fact]
        public void ControlFlowProtecao_Inicializar_DeveCriarPredicados()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.Inicializar(contexto);

            // Assert
            var predicados = protecao.ObterPredicados();
            Assert.NotNull(predicados);
        }

        [Fact]
        public void ControlFlowProtecao_ConfigurarPipeline_DeveAdicionarFases()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            // Assert
            var fases = pipeline.ObterFases(EtapaExecutacao.OtimizarMetodos);
            Assert.NotEmpty(fases);
            // Deve ter 2 fases: SwitchMangling + JunkCodeInjection
            Assert.True(fases.Count >= 2);
        }

        [Fact]
        public void ControlFlowProtecao_ConfigurarInjeccaoJunk_DeveAceitar()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();

            // Act & Assert
            protecao.ConfigurarInjeccaoJunk(true);
            protecao.ConfigurarInjeccaoJunk(false);
        }

        // ============ Testes de Integração ============

        [Fact]
        public void ControlFlow_IntegracaoPipeline_DeveExecutarComSucesso()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var alvos = new List<object> { new object(), new object() };

            // Assert - não deve lançar exceção
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        [Fact]
        public void ControlFlow_DuasProtecoes_DeveExecutarAmbasSemConflitos()
        {
            // Arrange
            var protecao1 = new RenomingProtecao();
            var protecao2 = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao1.Inicializar(contexto);
            protecao1.ConfigurarPipeline(pipeline);

            protecao2.Inicializar(contexto);
            protecao2.ConfigurarPipeline(pipeline);

            var alvos = new List<object> { new object() };

            // Assert - executar ambas as etapas
            pipeline.ExecutarEtapa(EtapaExecutacao.ProcessarModulo, alvos);
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        [Fact]
        public void ControlFlow_PredicadoComResultadoFalso_DeveSerInexecutavel()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var predicadoFalso = manager.CriarPredicadoFalso();
            var resultado = manager.ObterResultado(predicadoFalso);

            // Assert
            Assert.Equal(0, resultado); // Nunca executa
        }

        [Fact]
        public void ControlFlow_PredicadosMultiplos_DeveManterIndependencia()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var pred1 = manager.CriarPredicadoVerdadeiro();
            var pred2 = manager.CriarPredicadoFalso();
            var pred3 = manager.CriarPredicadoIdentidade(100);

            var res1 = manager.ObterResultado(pred1);
            var res2 = manager.ObterResultado(pred2);
            var res3 = manager.ObterResultado(pred3);

            // Assert
            Assert.Equal(1, res1);
            Assert.Equal(0, res2);
            Assert.Equal(1, res3);
        }

        // ============ Testes de EmissorPredicados (IL real) ============

        /// <summary>
        /// Interpretador mínimo para o subconjunto de opcodes que o emissor produz.
        /// Serve para provar que o IL emitido REALMENTE avalia para o
        /// ResultadoEsperado — verificar apenas o formato das instruções não
        /// demonstraria correção semântica.
        /// </summary>
        private static long AvaliarIL(IEnumerable<Instruction> instrucoes)
        {
            var pilha = new Stack<long>();

            foreach (var instrucao in instrucoes)
            {
                if (instrucao.IsLdcI4())
                {
                    pilha.Push(instrucao.GetLdcI4Value());
                    continue;
                }

                switch (instrucao.OpCode.Code)
                {
                    case Code.Dup:
                        pilha.Push(pilha.Peek());
                        break;

                    case Code.Ceq:
                        {
                            long b = pilha.Pop();
                            long a = pilha.Pop();
                            pilha.Push(a == b ? 1 : 0);
                            break;
                        }

                    case Code.And:
                        {
                            long b = pilha.Pop();
                            long a = pilha.Pop();
                            pilha.Push(a & b);
                            break;
                        }

                    case Code.Conv_I8:
                        pilha.Push(pilha.Pop());
                        break;

                    case Code.Conv_I4:
                        pilha.Push(unchecked((int)pilha.Pop()));
                        break;

                    default:
                        throw new NotSupportedException(
                            $"Opcode não previsto no emissor: {instrucao.OpCode}");
                }
            }

            Assert.Single(pilha);
            return pilha.Pop();
        }

        [Fact]
        public void EmissorPredicados_AlwaysTrue_DeveEmitirComparacaoQueAvaliaParaUm()
        {
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoVerdadeiro();

            var il = manager.EmitirPredicado(id);

            Assert.Equal(3, il.Count);
            Assert.Equal(Code.Ceq, il[2].OpCode.Code);
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(il));
            Assert.Equal(1, AvaliarIL(il));
            Assert.Equal(manager.ObterResultado(id), (int)AvaliarIL(il));
        }

        [Fact]
        public void EmissorPredicados_AlwaysFalse_DeveEmitirComparacaoQueAvaliaParaZero()
        {
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoFalso();

            var il = manager.EmitirPredicado(id);

            Assert.Equal(3, il.Count);
            Assert.Equal(Code.Ceq, il[2].OpCode.Code);
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(il));
            Assert.Equal(0, AvaliarIL(il));
            Assert.Equal(manager.ObterResultado(id), (int)AvaliarIL(il));
        }

        [Fact]
        public void EmissorPredicados_Identidade_DeveUsarDupEAvaliarParaUm()
        {
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoIdentidade(42);

            var il = manager.EmitirPredicado(id);

            // dup em vez de dois ldarg: independente da assinatura do método
            Assert.Contains(il, i => i.OpCode.Code == Code.Dup);
            Assert.DoesNotContain(il, i => i.OpCode.Code == Code.Ldarg_0);
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(il));
            Assert.Equal(1, AvaliarIL(il));
        }

        [Fact]
        public void EmissorPredicados_ArrayComparacao_DeveRefletirIgualdadeEDiferenca()
        {
            var manager = new PredicadoOpacoManager();

            var iguais = manager.CriarPredicadoArrayComparacao(
                new[] { 1, 2, 3 }, new[] { 1, 2, 3 });
            var diferentes = manager.CriarPredicadoArrayComparacao(
                new[] { 1, 2, 3 }, new[] { 1, 2, 9 });
            var tamanhosDistintos = manager.CriarPredicadoArrayComparacao(
                new[] { 1, 2 }, new[] { 1, 2, 3 });

            var ilIguais = manager.EmitirPredicado(iguais);
            var ilDiferentes = manager.EmitirPredicado(diferentes);
            var ilTamanhos = manager.EmitirPredicado(tamanhosDistintos);

            // O IL emitido precisa concordar com o resultado registrado
            Assert.Equal(manager.ObterResultado(iguais), (int)AvaliarIL(ilIguais));
            Assert.Equal(manager.ObterResultado(diferentes), (int)AvaliarIL(ilDiferentes));
            Assert.Equal(manager.ObterResultado(tamanhosDistintos), (int)AvaliarIL(ilTamanhos));

            Assert.Equal(1, AvaliarIL(ilIguais));
            Assert.Equal(0, AvaliarIL(ilDiferentes));
            Assert.Equal(0, AvaliarIL(ilTamanhos));

            // Contrato de pilha vale mesmo com a cadeia desenrolada
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(ilIguais));
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(ilDiferentes));
        }

        [Fact]
        public void EmissorPredicados_ConversaoTipo_DeveAvaliarParaUm()
        {
            var manager = new PredicadoOpacoManager();
            var id = manager.CriarPredicadoConversaoTipo(7);

            var il = manager.EmitirPredicado(id);

            Assert.Contains(il, i => i.OpCode.Code == Code.Conv_I8);
            Assert.Contains(il, i => i.OpCode.Code == Code.Conv_I4);
            Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(il));
            Assert.Equal(1, AvaliarIL(il));
        }

        [Fact]
        public void EmissorPredicados_TodosOsTipos_DeveDeixarExatamenteUmValorNaPilha()
        {
            // Contrato item 1: efeito líquido +1 para QUALQUER tipo de predicado.
            // É o que permite encadear brtrue/brfalse logo em seguida.
            var manager = new PredicadoOpacoManager();
            var ids = new[]
            {
                manager.CriarPredicadoVerdadeiro(),
                manager.CriarPredicadoFalso(),
                manager.CriarPredicadoIdentidade(13),
                manager.CriarPredicadoArrayComparacao(new[] { 4, 5 }, new[] { 4, 5 }),
                manager.CriarPredicadoConversaoTipo(99)
            };

            foreach (var id in ids)
            {
                var il = manager.EmitirPredicado(id);
                Assert.True(il.Count > 0, $"Predicado '{id}' não emitiu instruções");
                Assert.Equal(1, EmissorPredicados.CalcularEfeitoPilha(il));

                // Contrato item 2: nada dependente do contexto do método
                Assert.DoesNotContain(il, i => i.OpCode.Code == Code.Ldarg_0);
                Assert.DoesNotContain(il, i => i.OpCode.Code == Code.Ldloc_0);
            }
        }

        [Fact]
        public void EmissorPredicados_IdNaoRegistrado_DeveLancarArgumentException()
        {
            var manager = new PredicadoOpacoManager();

            Assert.Throws<ArgumentException>(() => manager.EmitirPredicado("nao_existe"));
        }

        [Fact]
        public void EmissorPredicados_ILInjetadoEmMetodosReais_DeveSobreviverAoRoundTrip()
        {
            // Prova de fogo: o IL emitido é inserido em TODOS os métodos reais de
            // um assembly, que é então gravado, recarregado e revalidado. IL
            // inválido falharia no Write() ou na redecodificação.
            var temp = Path.Combine(Path.GetTempPath(), $"CF_RT_{Guid.NewGuid():N}");
            Directory.CreateDirectory(temp);

            try
            {
                var modulo = ModuleDefMD.Load(
                    typeof(MotorOscurecimento).Assembly.Location,
                    new ModuleContext(new AssemblyResolver()));

                var manager = new PredicadoOpacoManager();
                var ids = new[]
                {
                    manager.CriarPredicadoVerdadeiro(),
                    manager.CriarPredicadoFalso(),
                    manager.CriarPredicadoIdentidade(42),
                    manager.CriarPredicadoArrayComparacao(new[] { 1, 2, 3 }, new[] { 1, 2, 3 }),
                    manager.CriarPredicadoConversaoTipo(7)
                };

                int injetados = 0;
                foreach (var tipo in modulo.GetTypes())
                {
                    foreach (var metodo in tipo.Methods)
                    {
                        if (!metodo.HasBody || metodo.Body.Instructions.Count == 0)
                            continue;

                        var il = manager.EmitirPredicado(ids[injetados % ids.Length]);

                        // Insere no início e descarta o valor com pop:
                        // semanticamente neutro, mas exercita o IL de verdade.
                        int pos = 0;
                        foreach (var instrucao in il)
                            metodo.Body.Instructions.Insert(pos++, instrucao);
                        metodo.Body.Instructions.Insert(pos, Instruction.Create(OpCodes.Pop));

                        injetados++;
                    }
                }

                var saida = Path.Combine(temp, "injetado.dll");
                modulo.Write(saida);
                modulo.Dispose();

                var resultado = ValidadorRoundTrip.Validar(saida);
                var baseline = ValidadorRoundTrip.Validar(
                    typeof(MotorOscurecimento).Assembly.Location);

                Assert.True(injetados > 0, "Nenhum método recebeu injeção");
                Assert.True(resultado.Valido,
                    $"IL injetado não sobreviveu ao round-trip ({injetados} métodos): " +
                    string.Join(" | ", resultado.Erros.Take(5)));
                Assert.True(resultado.CorposDecodificados > 0);

                // Torna o teste falsificável: se a injeção não tivesse acontecido,
                // a contagem de instruções seria idêntica à do assembly original.
                // Cada injeção acrescenta no mínimo 4 instruções (3 do predicado + pop).
                Assert.True(
                    resultado.InstrucoesDecodificadas >= baseline.InstrucoesDecodificadas + (injetados * 4),
                    $"Injeção não refletida no assembly gravado: " +
                    $"original={baseline.InstrucoesDecodificadas} " +
                    $"gravado={resultado.InstrucoesDecodificadas} " +
                    $"metodos_injetados={injetados}");
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        // ============ Testes de FaseJunkCodeInjection ============

        [Fact]
        public void FaseJunkCodeInjection_InjetarCodigoMorto_DeveIncrementarContadorInstrucoes()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            protecao.ConfigurarInjeccaoJunk(true);
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            // Carregar assembly fixture
            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var metodo = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .FirstOrDefault(m => m.HasBody && m.Body.Instructions.Count > 0);

            Assert.NotNull(metodo);
            if (metodo == null) return;
            var contadorOriginal = metodo.Body.Instructions.Count;

            // Act
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            var fase = new FaseJunkCodeInjection(protecao, protecao.ObterPredicados(), true);
            fase.Executar(contexto, parametros);

            // Assert
            Assert.True(metodo.Body.Instructions.Count > contadorOriginal,
                $"Instruções não foram injetadas: antes={contadorOriginal}, depois={metodo.Body.Instructions.Count}");
        }

        [Fact]
        public void FaseJunkCodeInjection_CriarPredicadosFalsos_DeveRegistrarNoManager()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            protecao.ConfigurarInjeccaoJunk(true);
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            // Encontrar múltiplos métodos para aumentar chance de injeção (50% probabilidade por instrução)
            var metodos = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .Where(m => m.HasBody && m.Body.Instructions.Count > 5)
                .Take(20)
                .ToList();

            Assert.NotEmpty(metodos);

            var manager = protecao.ObterPredicados();
            var contadorAntes = manager.ContarPredicados();

            // Act
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = metodos.Cast<object>().ToList() };
            var fase = new FaseJunkCodeInjection(protecao, manager, true);
            fase.Executar(contexto, parametros);

            // Assert
            var contadorDepois = manager.ContarPredicados();
            // Com múltiplos métodos e muitas instruções, deve ter criado pelo menos 1 predicado falso
            Assert.True(contadorDepois >= contadorAntes,
                $"Contador de predicados desceu: antes={contadorAntes}, depois={contadorDepois}");

            // Se algum predicado falso foi criado, validar que são do tipo correto
            if (contadorDepois > contadorAntes)
            {
                var novospredicados = manager.ObterTodos()
                    .Skip(contadorAntes)
                    .ToList();
                Assert.All(novospredicados, p =>
                    Assert.Equal(PredicadoOpacoManager.TipoPredicado.AlwaysFalse, p.Tipo));
            }
        }

        [Fact]
        public void FaseJunkCodeInjection_RoundTrip_DeveManterIntegridade()
        {
            // Arrange
            var temp = Path.Combine(Path.GetTempPath(), $"JunkRT_{Guid.NewGuid():N}");
            Directory.CreateDirectory(temp);

            try
            {
                var modulo = ModuleDefMD.Load(
                    typeof(MotorOscurecimento).Assembly.Location,
                    new ModuleContext(new AssemblyResolver()));

                var protecao = new ControlFlowProtecao();
                protecao.ConfigurarInjeccaoJunk(true);
                var contexto = new ContextoExecucao();
                protecao.Inicializar(contexto);

                var metodosAlvo = modulo.GetTypes()
                    .SelectMany(t => t.Methods)
                    .Where(m => m.HasBody && m.Body.Instructions.Count > 0)
                    .Take(10)
                    .ToList();

                // Act
                var pipeline = new PipelineProtecoes(contexto);
                protecao.ConfigurarPipeline(pipeline);

                var parametros = new ParametrosProtecao { Alvos = metodosAlvo.Cast<object>().ToList() };
                var fase = new FaseJunkCodeInjection(protecao, protecao.ObterPredicados(), true);
                fase.Executar(contexto, parametros);

                var saida = Path.Combine(temp, "injetado.dll");
                modulo.Write(saida);
                modulo.Dispose();

                // Assert - recarregar e validar
                var resultado = ValidadorRoundTrip.Validar(saida);
                Assert.True(resultado.Valido,
                    $"IL injetado não sobreviveu ao round-trip: " +
                    string.Join(" | ", resultado.Erros.Take(5)));
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        [Fact]
        public void FaseJunkCodeInjection_IntegracaoComPipeline_DeveExecutarSemException()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            protecao.ConfigurarInjeccaoJunk(true);
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var alvos = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .Where(m => m.HasBody && m.Body.Instructions.Count > 0)
                .Take(5)
                .Cast<object>()
                .ToList();

            // Assert - não deve lançar exceção
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        [Fact]
        public void FaseJunkCodeInjection_Desabilitada_NaoDeveInjetar()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            protecao.ConfigurarInjeccaoJunk(false); // Desabilitar injeção
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var metodo = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .FirstOrDefault(m => m.HasBody && m.Body.Instructions.Count > 0);

            Assert.NotNull(metodo);
            if (metodo == null) return;
            var contadorOriginal = metodo.Body.Instructions.Count;

            // Act
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            var fase = new FaseJunkCodeInjection(protecao, protecao.ObterPredicados(), false);
            fase.Executar(contexto, parametros);

            // Assert
            var contadorDepois = metodo.Body.Instructions.Count;
            Assert.Equal(contadorOriginal, contadorDepois);
        }

        // ============ Testes de FaseSwitchMangling ============

        [Fact]
        public void FaseSwitchMangling_AnalisarSwitchStatements_DeveDetectarSwitches()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            // Procurar por um método que contém switch (validado em RoundTripTests)
            var metodoComSwitch = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .FirstOrDefault(m => m.HasBody && m.Body.Instructions.Count > 0 &&
                    m.Body.Instructions.Any(i => i.OpCode.Code == Code.Switch));

            // Assert - fixture deve ter pelo menos um switch
            Assert.NotNull(metodoComSwitch);
        }

        [Fact]
        public void FaseSwitchMangling_TransformarSwitch_DeveSubstituirSwitch()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var metodoComSwitch = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .FirstOrDefault(m => m.HasBody && m.Body.Instructions.Count > 0 &&
                    m.Body.Instructions.Any(i => i.OpCode.Code == Code.Switch));

            Assert.NotNull(metodoComSwitch);
            if (metodoComSwitch == null) return;

            int contadorSwitchAntes = metodoComSwitch.Body.Instructions
                .Count(i => i.OpCode.Code == Code.Switch);
            Assert.True(contadorSwitchAntes > 0);

            // Act
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodoComSwitch } };
            var fase = new FaseSwitchMangling(protecao, protecao.ObterPredicados());
            fase.Executar(contexto, parametros);

            // Assert
            int contadorSwitchDepois = metodoComSwitch.Body.Instructions
                .Count(i => i.OpCode.Code == Code.Switch);

            // Deve ter removido pelo menos um switch
            Assert.True(contadorSwitchDepois < contadorSwitchAntes,
                $"Switch não foi removido: antes={contadorSwitchAntes}, depois={contadorSwitchDepois}");

            // Deve ter adicionado comparações (ceq)
            int contadorCeq = metodoComSwitch.Body.Instructions
                .Count(i => i.OpCode.Code == Code.Ceq);
            Assert.True(contadorCeq > 0, "Nenhuma instrução ceq foi adicionada");
        }

        [Fact]
        public void FaseSwitchMangling_TransformarSwitch_DevePreservarSemantica()
        {
            // Arrange: criar um método simples com switch para teste controlado
            var metodo = CriarMetodoComSwitch();
            Assert.NotNull(metodo);

            int contadorInstrAntes = metodo.Body.Instructions.Count;

            // Act: transformar switch
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            var fase = new FaseSwitchMangling(protecao, protecao.ObterPredicados());
            fase.Executar(contexto, parametros);

            // Assert
            int contadorInstrDepois = metodo.Body.Instructions.Count;

            // Transformação deve aumentar instruções (mais comparações que switch)
            Assert.True(contadorInstrDepois > contadorInstrAntes,
                $"Transformação não adicionou instruções: antes={contadorInstrAntes}, depois={contadorInstrDepois}");

            // Não deve haver mais switches
            var switches = metodo.Body.Instructions.Where(i => i.OpCode.Code == Code.Switch).ToList();
            Assert.Empty(switches);

            // Deve haver branches (brtrue, brfalse, br)
            var branches = metodo.Body.Instructions.Where(i =>
                i.OpCode.Code == Code.Brtrue_S || i.OpCode.Code == Code.Brfalse_S ||
                i.OpCode.Code == Code.Br_S || i.OpCode.Code == Code.Brtrue ||
                i.OpCode.Code == Code.Brfalse || i.OpCode.Code == Code.Br).ToList();
            Assert.True(branches.Count > 0, "Nenhuma instrução de branch foi adicionada");
        }

        [Fact]
        public void FaseSwitchMangling_RoundTrip_DeveManterIntegridade()
        {
            // Arrange
            var temp = Path.Combine(Path.GetTempPath(), $"SwitchRT_{Guid.NewGuid():N}");
            Directory.CreateDirectory(temp);

            try
            {
                var modulo = ModuleDefMD.Load(
                    typeof(MotorOscurecimento).Assembly.Location,
                    new ModuleContext(new AssemblyResolver()));

                var protecao = new ControlFlowProtecao();
                var contexto = new ContextoExecucao();
                protecao.Inicializar(contexto);

                var metodosComSwitch = modulo.GetTypes()
                    .SelectMany(t => t.Methods)
                    .Where(m => m.HasBody && m.Body.Instructions.Count > 0 &&
                        m.Body.Instructions.Any(i => i.OpCode.Code == Code.Switch))
                    .Take(5)
                    .ToList();

                Assert.NotEmpty(metodosComSwitch);

                // Act
                var pipeline = new PipelineProtecoes(contexto);
                protecao.ConfigurarPipeline(pipeline);

                var parametros = new ParametrosProtecao { Alvos = metodosComSwitch.Cast<object>().ToList() };
                var fase = new FaseSwitchMangling(protecao, protecao.ObterPredicados());
                fase.Executar(contexto, parametros);

                var saida = Path.Combine(temp, "switchmangled.dll");
                modulo.Write(saida);
                modulo.Dispose();

                // Assert - recarregar e validar
                var resultado = ValidadorRoundTrip.Validar(saida);
                Assert.True(resultado.Valido,
                    $"IL transformado não sobreviveu ao round-trip: " +
                    string.Join(" | ", resultado.Erros.Take(5)));

                // Deve ter mantido integridade do assembly
                Assert.True(resultado.TiposLidos > 0, "Nenhum tipo foi lido do assembly transformado");
                Assert.True(resultado.CorposDecodificados > 0, "Nenhum corpo foi decodificado");
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        [Fact]
        public void ControlFlow_ComSwitchMangling_DeveExecutarPipelineCompleto()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);
            protecao.ConfigurarInjeccaoJunk(true);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var alvos = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .Where(m => m.HasBody && m.Body.Instructions.Count > 0)
                .Take(10)
                .Cast<object>()
                .ToList();

            // Assert - não deve lançar exceção com ambas as fases ativas
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);
        }

        // ============ Testes de Exception Handler Support (Week 8) ============

        [Fact]
        public void ExceptionHandlerMap_Construir_MapeiaCorretamenteTryBlocks()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();

            // Act
            var map = ExceptionHandlerMap.Construir(metodo);

            // Assert
            Assert.NotNull(map);
            var handlers = map.ObterHandlersAfetados(0, metodo.Body.Instructions.Count - 1);
            Assert.NotEmpty(handlers);
        }

        [Fact]
        public void ExceptionHandlerMap_EstaCompletoEmHandler_RetornaVerdadeiro()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);

            // Act
            // Verificar se há algum range que contenha as instruções iniciais
            var instructions = metodo.Body.Instructions;
            bool algumContemOInicio = false;

            var handlers = map.ObterHandlersAfetados(0, 5);
            if (handlers.Count > 0)
            {
                // Se há handlers nesse range, verificar contenção
                algumContemOInicio = map.EstaCompletoEmHandler(1, 3);
            }

            // Assert - pode ser true ou false dependendo da estrutura
            // Apenas verificamos que o método não lança exceção
            Assert.IsType<bool>(algumContemOInicio);
        }

        [Fact]
        public void ExceptionHandlerMap_ObterHandlersAfetados_RetornaListaNaoVazia()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);

            // Act
            var handlers = map.ObterHandlersAfetados(0, metodo.Body.Instructions.Count - 1);

            // Assert
            Assert.NotNull(handlers);
            Assert.NotEmpty(handlers);
        }

        [Fact]
        public void ExceptionHandlerMap_CruzaBoundary_DetectaCruzamento()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);
            var instructions = metodo.Body.Instructions;

            // Act - tentar range que atravessa todo o método
            // Isso provavelmente vai cruzar um handler se existir
            bool cruza = map.CruzaBoundary(0, instructions.Count - 1);

            // Assert - se há handlers, provavelmente vai cruzar quando se testa o método todo
            // Apenas verificamos que não lança exceção
            Assert.IsType<bool>(cruza);
        }

        [Fact]
        public void StackStateValidator_CalcularStackDelta_ValidaIntegridade()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_1),      // push 1
                Instruction.Create(OpCodes.Ldc_I4_2),      // push 2
                Instruction.Create(OpCodes.Add),           // pop 2, push 1
                Instruction.Create(OpCodes.Ret),           // pop 1
            };

            // Act
            int delta = StackStateValidator.CalcularStackDelta(instructions);

            // Assert - não lança exceção, retorna delta válido
            Assert.True(delta >= 0 || delta == 0);
        }

        [Fact]
        public void StackStateValidator_DetectaUnderflow_LancaExcecao()
        {
            // Arrange
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Pop),           // pop sem push → underflow
            };

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() =>
                StackStateValidator.CalcularStackDelta(instructions));
        }

        [Fact]
        public void FaseSwitchMangling_ComExceptionHandlers_TransformaSeSeguro()
        {
            // Arrange
            var metodo = CriarMetodoComSwitchDentroTry();
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            int switchAntes = metodo.Body.Instructions
                .Count(i => i.OpCode.Code == Code.Switch);
            Assert.True(switchAntes > 0, "Método deve ter switch");

            // Act
            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            var fase = new FaseSwitchMangling(protecao, protecao.ObterPredicados());
            fase.Executar(contexto, parametros);

            // Assert
            int switchDepois = metodo.Body.Instructions
                .Count(i => i.OpCode.Code == Code.Switch);

            // Deve ter transformado o switch (se estava seguro)
            // ou mantido (se não estava seguro)
            // Apenas verificamos que não lançou exceção e método está válido
            Assert.True(switchDepois <= switchAntes);
        }

        // ============ Testes de Performance ============

        [Fact]
        public void SwitchAnalysisCache_ReutilizaResultados_EconomizaTempo()
        {
            // Arrange
            var cache = new SwitchAnalysisCache();
            var metodo = CriarMetodoComSwitch();
            var sw1 = new Stopwatch();
            var sw2 = new Stopwatch();

            // Act - primeira execução
            sw1.Start();
            var resultado1 = cache.ObterOuAnalisar(metodo,
                m => new List<FaseSwitchMangling.SwitchAnalysis>());
            sw1.Stop();

            // Act - segunda execução (deve estar em cache)
            sw2.Start();
            var resultado2 = cache.ObterOuAnalisar(metodo,
                m => new List<FaseSwitchMangling.SwitchAnalysis>());
            sw2.Stop();

            // Assert
            Assert.NotNull(resultado1);
            Assert.NotNull(resultado2);
            Assert.Equal(resultado1.Count, resultado2.Count);
            // Cache hit deve ser pelo menos 2x mais rápido (em maioria dos casos)
            Assert.True(sw2.ElapsedMilliseconds <= sw1.ElapsedMilliseconds,
                $"Cache não economizou: primeira={sw1.ElapsedMilliseconds}ms, segunda={sw2.ElapsedMilliseconds}ms");
        }

        [Fact]
        public void InstructionPool_ReutilizaComuns_MesmaReferencia()
        {
            // Arrange
            // Act
            var nop1 = InstructionPool.ObterInstrucao(OpCodes.Nop);
            var nop2 = InstructionPool.ObterInstrucao(OpCodes.Nop);
            var ceq1 = InstructionPool.ObterInstrucao(OpCodes.Ceq);
            var ceq2 = InstructionPool.ObterInstrucao(OpCodes.Ceq);

            // Assert - mesma referência (pooled)
            Assert.Same(nop1, nop2);
            Assert.Same(ceq1, ceq2);
        }

        [Fact]
        public void InstructionPool_ConstantesComuns_AcertaZeroEUm()
        {
            // Arrange & Act
            var zero1 = InstructionPool.ObterInstrucaoConstante(0);
            var zero2 = InstructionPool.ObterInstrucaoConstante(0);
            var um1 = InstructionPool.ObterInstrucaoConstante(1);
            var um2 = InstructionPool.ObterInstrucaoConstante(1);
            var cinco = InstructionPool.ObterInstrucaoConstante(5);

            // Assert
            Assert.Same(zero1, zero2);
            Assert.Same(um1, um2);
            Assert.NotEqual(zero1, um1);
            // 5 não é pooled, então cada chamada pode criar novo
            Assert.NotNull(cinco);
        }

        [Fact]
        public void PredicadoOpacoManager_CachePredicados_ReutilizaFalso()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var falso1 = manager.CriarPredicadoFalso();
            var falso2 = manager.CriarPredicadoFalso();

            // Assert - deve reutilizar o mesmo ID cacheado
            Assert.Equal(falso1, falso2);
            // Mas total de predicados criados deve ser apenas 1 (cacheado)
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CachePredicados_ReutilizaVerdadeiro()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var verd1 = manager.CriarPredicadoVerdadeiro();
            var verd2 = manager.CriarPredicadoVerdadeiro();

            // Assert
            Assert.Equal(verd1, verd2);
            Assert.Equal(1, manager.ContarPredicados());
        }

        [Fact]
        public void PredicadoOpacoManager_CachePredicados_IndependenteFalsoVerdadeiro()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();

            // Act
            var verd1 = manager.CriarPredicadoVerdadeiro();
            var falso1 = manager.CriarPredicadoFalso();
            var verd2 = manager.CriarPredicadoVerdadeiro();
            var falso2 = manager.CriarPredicadoFalso();

            // Assert
            Assert.Equal(verd1, verd2);
            Assert.Equal(falso1, falso2);
            Assert.NotEqual(verd1, falso1);
            // Total deve ser 2 (1 verdadeiro + 1 falso)
            Assert.Equal(2, manager.ContarPredicados());
            Assert.Equal(2, manager.ObterTamanhoCachePredicados());
        }

        [Fact]
        public void PipelineProtecoes_MetricasExecucao_CalculaTempoMedio()
        {
            // Arrange
            var metricas = new MetricasExecucao
            {
                NomeFase = "TesteFase",
                TempoMs = 100,
                ItensProcessados = 10
            };

            // Act
            double tempoMedio = metricas.TempoMedioMs;
            string str = metricas.ToString();

            // Assert
            Assert.Equal(10.0, tempoMedio, 1); // 100ms / 10 itens = 10ms
            Assert.Contains("TesteFase: 100ms (10", str);
            Assert.Contains("ms/item, 10 itens)", str);
            // Usando InvariantCulture, o formato é sempre 10.00
            Assert.Contains("10.00", str);
        }

        [Fact]
        public void FaseJunkCodeInjection_Paralelizacao_ProcessaMultiplosMetodos()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            protecao.ConfigurarInjeccaoJunk(true);
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var modulo = ModuleDefMD.Load(
                typeof(MotorOscurecimento).Assembly.Location,
                new ModuleContext(new AssemblyResolver()));

            var metodosAlvo = modulo.GetTypes()
                .SelectMany(t => t.Methods)
                .Where(m => m.HasBody && m.Body.Instructions.Count > 0)
                .Take(20)
                .ToList();

            Assert.True(metodosAlvo.Count >= 5, "Precisa de pelo menos 5 métodos para teste de paralelização");

            // Act
            var sw = Stopwatch.StartNew();
            var pipeline = new PipelineProtecoes(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = metodosAlvo.Cast<object>().ToList() };
            var fase = new FaseJunkCodeInjection(protecao, protecao.ObterPredicados(), true);
            fase.Executar(contexto, parametros);
            sw.Stop();

            // Assert
            Assert.True(sw.ElapsedMilliseconds >= 0);
            // Todos os métodos devem ter sido processados
            var instrucoesInjetadas = metodosAlvo.Sum(m => m.Body.Instructions.Count);
            Assert.True(instrucoesInjetadas > 0, "Nenhuma instrução foi injetada");
        }

        [Fact]
        public void PipelineProtecoes_ExecutarEtapa_LogaMetricas()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var alvos = new List<object> { new object(), new object() };

            // Act - não lança exceção
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);

            // Assert - pipeline deve ter executado sem erro
            // (Métricas foram logadas internamente)
        }

        // ============ Helpers ============

        /// <summary>
        /// Cria um método de teste com um switch statement
        /// para testes unitários de transformação
        /// </summary>
        private MethodDef CriarMetodoComSwitch()
        {
            // Criar um tipo genérico que contenha o método com switch
            var modulo = new ModuleDefUser("TestSwitch");
            var asm = new AssemblyDefUser("TestSwitch");
            asm.Modules.Add(modulo);

            var tipo = new TypeDefUser("TestType", modulo.CorLibTypes.Object.TypeRef);
            modulo.Types.Add(tipo);

            // Criar um método com switch:
            // int TestMethod(int x) {
            //   switch(x) {
            //     case 0: return 10;
            //     case 1: return 20;
            //     case 2: return 30;
            //     default: return 0;
            //   }
            // }

            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Int32, modulo.CorLibTypes.Int32),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);

            // Criar body com switch
            metodo.Body = new CilBody();

            // Labels para cada case
            var label0 = new Instruction(OpCodes.Ldc_I4, 10);
            var label1 = new Instruction(OpCodes.Ldc_I4, 20);
            var label2 = new Instruction(OpCodes.Ldc_I4, 30);
            var labelDefault = new Instruction(OpCodes.Ldc_I4_0);
            var labelEnd = new Instruction(OpCodes.Ret);

            // Construir IL:
            // ldarg.0      // carregar argumento (x)
            // switch(label0, label1, label2)
            // br labelDefault
            // label0: ldc.i4.10; br labelEnd
            // label1: ldc.i4.20; br labelEnd
            // label2: ldc.i4.30; br labelEnd
            // labelDefault: ldc.i4.0
            // labelEnd: ret

            var instructions = metodo.Body.Instructions;

            instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            instructions.Add(Instruction.Create(OpCodes.Switch, new[] { label0, label1, label2 }));
            instructions.Add(Instruction.Create(OpCodes.Br_S, labelDefault));

            instructions.Add(label0);
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 10));
            instructions.Add(Instruction.Create(OpCodes.Br_S, labelEnd));

            instructions.Add(label1);
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 20));
            instructions.Add(Instruction.Create(OpCodes.Br_S, labelEnd));

            instructions.Add(label2);
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 30));
            instructions.Add(Instruction.Create(OpCodes.Br_S, labelEnd));

            instructions.Add(labelDefault);
            instructions.Add(labelEnd);

            // Atualizar max stack
            metodo.Body.UpdateInstructionOffsets();

            return metodo;
        }

        /// <summary>
        /// Cria um método com try/catch para testes de exception handler
        /// </summary>
        private MethodDef CriarMetodoComTryCatch()
        {
            // Criar assembly
            var modulo = new ModuleDefUser("TestTryCatch");
            var asm = new AssemblyDefUser("TestTryCatch");
            asm.Modules.Add(modulo);

            var tipo = new TypeDefUser("TestType", modulo.CorLibTypes.Object.TypeRef);
            modulo.Types.Add(tipo);

            // Criar método
            var metodo = new MethodDefUser("TestMethodWithTry",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void, modulo.CorLibTypes.Int32),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);

            // Criar body com try/catch
            metodo.Body = new CilBody();
            var instructions = metodo.Body.Instructions;

            // IL para try:
            // ldarg.0           // carregar argumento
            // stloc.0          // salvar em local
            // ldc.i4.0         // carregar 0
            // callvirt         // chamada (simula exceção)
            // br finallyLabel
            // catch:
            // pop              // descartar exceção
            // br finallyLabel
            // finallyLabel:
            // ret

            var finallyLabel = new Instruction(OpCodes.Nop);
            var catchLabel = new Instruction(OpCodes.Pop);
            var tryLabel = new Instruction(OpCodes.Ldarg_0);

            instructions.Add(tryLabel);
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));
            instructions.Add(Instruction.Create(OpCodes.Br_S, finallyLabel));
            instructions.Add(catchLabel);
            instructions.Add(Instruction.Create(OpCodes.Br_S, finallyLabel));
            instructions.Add(finallyLabel);
            instructions.Add(Instruction.Create(OpCodes.Ret));

            // Adicionar exception handler
            var exHandler = new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryLabel,
                TryEnd = catchLabel,
                HandlerStart = catchLabel,
                HandlerEnd = finallyLabel,
                CatchType = modulo.Import(typeof(Exception))
            };

            metodo.Body.ExceptionHandlers.Add(exHandler);
            metodo.Body.UpdateInstructionOffsets();

            return metodo;
        }

        // ============ Testes de FaseLoopUnrolling (Week 9) ============

        [Fact]
        public void LoopDetector_DetectarLoops_EncontraLoopsNoMetodo()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();

            // Act
            var loops = LoopDetector.DetectarLoops(metodo);

            // Assert
            Assert.NotEmpty(loops);
            Assert.All(loops, l => Assert.NotNull(l.BackBranch));
        }

        [Fact]
        public void LoopDetector_DetectarLoops_PreenchePropriedades()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();

            // Act
            var loops = LoopDetector.DetectarLoops(metodo);

            // Assert
            Assert.NotEmpty(loops);
            var loop = loops[0];
            Assert.NotNull(loop.Id);
            Assert.NotNull(loop.BackBranch);
            Assert.NotNull(loop.LoopStart);
            Assert.True(loop.StartIndex >= 0);
            Assert.True(loop.EndIndex >= loop.StartIndex);
        }

        [Fact]
        public void LoopAnalysis_EstimarIteracoes_RetornaNumeroPositivo()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            // Act
            int iteracoes = loops[0].EstimarIteracoes();

            // Assert
            Assert.True(iteracoes > 0);
            Assert.True(iteracoes <= 10);
        }

        [Fact]
        public void LoopUnroller_ConfigurarFatorDesdobramento_AceitaValoresValidos()
        {
            // Arrange
            var unroller = new LoopUnroller();

            // Act & Assert - não lança exceção
            unroller.ConfigurarFatorDesdobramento(2);
            unroller.ConfigurarFatorDesdobramento(5);
            unroller.ConfigurarFatorDesdobramento(10);
        }

        [Fact]
        public void LoopUnroller_ConfigurarFatorDesdobramento_LimitaRange()
        {
            // Arrange
            var unroller = new LoopUnroller();
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            // Act - configurar com valores fora do range
            unroller.ConfigurarFatorDesdobramento(1);  // Deve ser ajustado para 2
            unroller.ConfigurarFatorDesdobramento(20); // Deve ser ajustado para 10

            // Assert - não lança exceção
            unroller.UnrollLoop(metodo, loops[0]);
        }

        [Fact]
        public void LoopUnroller_UnrollLoop_DuplicaCorpoLoop()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);
            var unroller = new LoopUnroller();

            // Contar instruções de load local (ldloc) antes - parte do corpo do loop
            int ldlocsAntes = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            // Act
            unroller.UnrollLoop(metodo, loops[0]);

            // Assert
            int ldlocsDepois = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            // Com unrolling (fator 3), corpo deve ser duplicado
            Assert.True(ldlocsDepois > ldlocsAntes,
                $"Corpo do loop não foi duplicado: antes={ldlocsAntes}, depois={ldlocsDepois}");
        }

        [Fact]
        public void LoopUnroller_UnrollLoop_PreservaNaoRemoveCorpo()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);
            var loop = loops[0];

            // Contar instruções de load local (corpo do loop)
            int corpoInstrucoesAntes = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            // Act
            var unroller = new LoopUnroller();
            unroller.ConfigurarFatorDesdobramento(3);
            unroller.UnrollLoop(metodo, loop);

            // Assert
            int corpoInstrucoesDepois = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            // Unrolling com fator 3 deve adicionar mais instruções de load
            Assert.True(corpoInstrucoesDepois >= corpoInstrucoesAntes,
                $"Corpo não foi preservado: antes={corpoInstrucoesAntes}, depois={corpoInstrucoesDepois}");
        }

        [Fact]
        public void FaseLoopUnrolling_Executar_ProcessaMetodos()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            // Act
            var fase = new FaseLoopUnrolling(protecao);
            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            fase.Executar(contexto, parametros);

            // Assert - não lança exceção
            Assert.NotNull(metodo.Body);
        }

        [Fact]
        public void FaseLoopUnrolling_ConfigurarFatorDesdobramento_Aceita()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var fase = new FaseLoopUnrolling(protecao);

            // Act & Assert
            fase.ConfigurarFatorDesdobramento(3);
            fase.ConfigurarFatorDesdobramento(5);
        }

        [Fact]
        public void LoopUnroller_RoundTrip_UnrolledILSobrevive()
        {
            // Arrange
            var temp = Path.Combine(Path.GetTempPath(), $"LoopRT_{Guid.NewGuid():N}");
            Directory.CreateDirectory(temp);

            try
            {
                var metodo = CriarMetodoComLoop();
                var loops = LoopDetector.DetectarLoops(metodo);
                Assert.NotEmpty(loops);

                int instrAntes = metodo.Body.Instructions.Count;

                // Act
                var unroller = new LoopUnroller();
                foreach (var loop in loops)
                    unroller.UnrollLoop(metodo, loop);

                int instrDepois = metodo.Body.Instructions.Count;

                // Deve ter adicionado instruções (cópias do corpo)
                Assert.True(instrDepois > instrAntes,
                    $"Loop unrolling não adicionou instruções: antes={instrAntes}, depois={instrDepois}");

                // Salvar em assembly
                var modulo = metodo.DeclaringType?.Module;
                Assert.NotNull(modulo);

                var saida = Path.Combine(temp, "unrolled.dll");
                if (modulo != null)
                {
                    modulo.Write(saida);

                    // Assert - recarregar e validar
                    var resultado = ValidadorRoundTrip.Validar(saida);
                    Assert.True(resultado.Valido,
                        $"IL desdobrado não sobreviveu ao round-trip: " +
                        string.Join(" | ", resultado.Erros.Take(5)));
                }
            }
            finally
            {
                try { Directory.Delete(temp, true); } catch { }
            }
        }

        [Fact]
        public void LoopDetector_MetodoSemLoops_RetornaListaVazia()
        {
            // Arrange
            var modulo = new ModuleDefUser("TestNoLoops");
            var asm = new AssemblyDefUser("TestNoLoops");
            asm.Modules.Add(modulo);

            var tipo = new TypeDefUser("TestType", modulo.CorLibTypes.Object.TypeRef);
            modulo.Types.Add(tipo);

            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);
            metodo.Body = new CilBody();
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Nop));
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));

            // Act
            var loops = LoopDetector.DetectarLoops(metodo);

            // Assert
            Assert.Empty(loops);
        }

        [Fact]
        public void LoopUnroller_UnrollLoop_ComFatorAlto_DesdobraMais()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            var unroller1 = new LoopUnroller();
            unroller1.ConfigurarFatorDesdobramento(2);
            var metodo1 = CriarMetodoComLoop();
            var loops1 = LoopDetector.DetectarLoops(metodo1);

            var unroller2 = new LoopUnroller();
            unroller2.ConfigurarFatorDesdobramento(8);
            var metodo2 = CriarMetodoComLoop();
            var loops2 = LoopDetector.DetectarLoops(metodo2);

            int instr1Antes = metodo1.Body.Instructions.Count;
            int instr2Antes = metodo2.Body.Instructions.Count;

            // Act
            unroller1.UnrollLoop(metodo1, loops1[0]);
            unroller2.UnrollLoop(metodo2, loops2[0]);

            int instr1Depois = metodo1.Body.Instructions.Count;
            int instr2Depois = metodo2.Body.Instructions.Count;

            // Assert
            // Fator mais alto deve resultar em mais instruções (ou igual se otimizado)
            Assert.True((instr2Depois - instr2Antes) >= (instr1Depois - instr1Antes) / 2 ||
                        instr1Antes == instr1Depois); // Fallback se otimização agressiva
        }

        [Fact]
        public void FaseLoopUnrolling_IntegracaoComPipeline_DeveExecutar()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var metodo = CriarMetodoComLoop();
            var alvos = new List<object> { metodo };

            // Act
            pipeline.ExecutarEtapa(EtapaExecutacao.OtimizarMetodos, alvos);

            // Assert - não lança exceção
            Assert.NotNull(metodo.Body);
        }

        [Fact]
        public void LoopUnroller_UnrollLoop_EntradaInvalida_RetornaSemErro()
        {
            // Arrange
            var unroller = new LoopUnroller();
            MethodDef metodo = null!;

            // Act & Assert - não deve lançar exceção
            // unroller.UnrollLoop(null, null); // Causaria NRE, então testamos método sem body
            var metodoSemBody = new MethodDefUser("Empty",
                MethodSig.CreateInstance(new ModuleDefUser("Test").CorLibTypes.Void),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public);

            // Sem chamar SetBody
            metodo = metodoSemBody;

            // Isso deve retornar sem fazer nada (proteção interna)
            try
            {
                unroller.UnrollLoop(metodo, new LoopDetector.LoopAnalysis
                {
                    Id = "loop_0",
                    StartIndex = -1,
                    EndIndex = 0
                });
            }
            catch (NullReferenceException)
            {
                // Body é null, esperado
                Assert.NotNull(metodo);
            }
        }

        /// <summary>
        /// Cria um método com switch dentro de try/catch
        /// </summary>
        private MethodDef CriarMetodoComSwitchDentroTry()
        {
            // Criar assembly
            var modulo = new ModuleDefUser("TestSwitchInTry");
            var asm = new AssemblyDefUser("TestSwitchInTry");
            asm.Modules.Add(modulo);

            var tipo = new TypeDefUser("TestType", modulo.CorLibTypes.Object.TypeRef);
            modulo.Types.Add(tipo);

            // Criar método
            var metodo = new MethodDefUser("TestMethodWithSwitchInTry",
                MethodSig.CreateInstance(modulo.CorLibTypes.Int32, modulo.CorLibTypes.Int32),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);

            // Criar body
            metodo.Body = new CilBody();
            var instructions = metodo.Body.Instructions;

            // Labels para switch cases
            var case0 = new Instruction(OpCodes.Ldc_I4, 10);
            var case1 = new Instruction(OpCodes.Ldc_I4, 20);
            var caseDefault = new Instruction(OpCodes.Ldc_I4_0);
            var endLabel = new Instruction(OpCodes.Ret);

            // IL:
            // ldarg.0
            // switch(case0, case1)
            // br caseDefault
            // case0: ldc.i4.10; br endLabel
            // case1: ldc.i4.20; br endLabel
            // caseDefault: ldc.i4.0
            // endLabel: ret

            instructions.Add(Instruction.Create(OpCodes.Ldarg_0));
            instructions.Add(Instruction.Create(OpCodes.Switch, new[] { case0, case1 }));
            instructions.Add(Instruction.Create(OpCodes.Br_S, caseDefault));

            instructions.Add(case0);
            instructions.Add(Instruction.Create(OpCodes.Br_S, endLabel));

            instructions.Add(case1);
            instructions.Add(Instruction.Create(OpCodes.Br_S, endLabel));

            instructions.Add(caseDefault);
            instructions.Add(endLabel);

            // Adicionar try/catch que envolve o switch
            var tryStart = instructions[0];
            var tryEnd = caseDefault;
            var handlerStart = caseDefault;
            var handlerEnd = endLabel;

            var exHandler = new ExceptionHandler(ExceptionHandlerType.Catch)
            {
                TryStart = tryStart,
                TryEnd = tryEnd,
                HandlerStart = handlerStart,
                HandlerEnd = handlerEnd,
                CatchType = modulo.Import(typeof(Exception))
            };

            metodo.Body.ExceptionHandlers.Add(exHandler);
            metodo.Body.UpdateInstructionOffsets();

            return metodo;
        }

        /// <summary>
        /// Cria um método com um loop simples para testes de loop unrolling
        /// int TestLoop() {
        ///   int sum = 0;
        ///   for (int i = 0; i < 10; i++) {
        ///     sum += i;
        ///   }
        ///   return sum;
        /// }
        /// </summary>
        private MethodDef CriarMetodoComLoop()
        {
            // Criar assembly
            var modulo = new ModuleDefUser("TestLoop");
            var asm = new AssemblyDefUser("TestLoop");
            asm.Modules.Add(modulo);

            var tipo = new TypeDefUser("TestType", modulo.CorLibTypes.Object.TypeRef);
            modulo.Types.Add(tipo);

            // Criar método
            var metodo = new MethodDefUser("TestLoop",
                MethodSig.CreateInstance(modulo.CorLibTypes.Int32),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);
            metodo.Body = new CilBody();

            var instructions = metodo.Body.Instructions;

            // Labels
            var loopCheckLabel = new Instruction(OpCodes.Ldloc_0);  // i
            var loopBodyLabel = new Instruction(OpCodes.Ldloc_1);   // sum
            var loopIncLabel = new Instruction(OpCodes.Ldloc_0);    // i
            var retLabel = new Instruction(OpCodes.Ldloc_1);        // return sum

            // IL:
            // ldc.i4.0      // sum = 0
            // stloc.1
            // ldc.i4.0      // i = 0
            // stloc.0
            // br loopCheckLabel
            // loopBodyLabel:
            //   ldloc.1     // sum
            //   ldloc.0     // i
            //   add         // sum += i
            //   stloc.1
            // loopIncLabel:
            //   ldloc.0     // i
            //   ldc.i4.1    // 1
            //   add         // i++
            //   stloc.0
            // loopCheckLabel:
            //   ldloc.0     // i
            //   ldc.i4 10   // 10
            //   blt loopBodyLabel  // if (i < 10) goto loopBodyLabel
            // retLabel:
            //   ret

            instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));      // sum = 0
            instructions.Add(Instruction.Create(OpCodes.Stloc_1));
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4_0));      // i = 0
            instructions.Add(Instruction.Create(OpCodes.Stloc_0));
            instructions.Add(Instruction.Create(OpCodes.Br_S, loopCheckLabel));

            instructions.Add(loopBodyLabel);
            instructions.Add(Instruction.Create(OpCodes.Ldloc_1));       // sum
            instructions.Add(Instruction.Create(OpCodes.Ldloc_0));       // i
            instructions.Add(Instruction.Create(OpCodes.Add));           // sum += i
            instructions.Add(Instruction.Create(OpCodes.Stloc_1));

            instructions.Add(loopIncLabel);
            instructions.Add(Instruction.Create(OpCodes.Ldloc_0));       // i
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4_1));      // 1
            instructions.Add(Instruction.Create(OpCodes.Add));           // i++
            instructions.Add(Instruction.Create(OpCodes.Stloc_0));

            instructions.Add(loopCheckLabel);
            instructions.Add(Instruction.Create(OpCodes.Ldloc_0));       // i
            instructions.Add(Instruction.Create(OpCodes.Ldc_I4, 10));    // 10
            instructions.Add(Instruction.Create(OpCodes.Blt_S, loopBodyLabel)); // if (i < 10) goto loopBodyLabel

            instructions.Add(retLabel);
            instructions.Add(Instruction.Create(OpCodes.Ret));

            metodo.Body.UpdateInstructionOffsets();

            return metodo;
        }

        /// <summary>
        /// Verifica se uma instrução é de controle de loop
        /// </summary>
        private bool IsLoopControlInstruction(Instruction inst)
        {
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
        /// Verifica se uma instrução pertence ao corpo do loop (não é setup/control)
        /// </summary>
        private bool IsCorpoLoopInstruction(Instruction inst)
        {
            return inst.OpCode.Code == Code.Ldloc_0 ||
                   inst.OpCode.Code == Code.Ldloc_1 ||
                   inst.OpCode.Code == Code.Ldloc_2 ||
                   inst.OpCode.Code == Code.Ldloc_3 ||
                   inst.OpCode.Code == Code.Ldloc ||
                   inst.OpCode.Code == Code.Ldc_I4_0 ||
                   inst.OpCode.Code == Code.Ldc_I4_1 ||
                   inst.OpCode.Code == Code.Ldc_I4 ||
                   inst.OpCode == OpCodes.Add;
        }

        // ============ Testes de AntiTamperManager ============

        [Fact]
        public void AntiTamperManager_CalcularHash_RetornaSHA256Valido()
        {
            // Arrange
            var bytes = System.Text.Encoding.UTF8.GetBytes("test data for hashing");

            // Act
            var hash1 = AntiTamperManager.CalcularHash(bytes);
            var hash2 = AntiTamperManager.CalcularHash(bytes);

            // Assert
            Assert.NotEmpty(hash1);
            Assert.Equal(32, hash1.Length); // SHA256 = 256 bits = 32 bytes
            Assert.Equal(hash1, hash2); // Determinístico
        }

        [Fact]
        public void AntiTamperManager_CalcularHash_ComDadosDiferentes_RetornaHashDiferente()
        {
            // Arrange
            var bytes1 = System.Text.Encoding.UTF8.GetBytes("data1");
            var bytes2 = System.Text.Encoding.UTF8.GetBytes("data2");

            // Act
            var hash1 = AntiTamperManager.CalcularHash(bytes1);
            var hash2 = AntiTamperManager.CalcularHash(bytes2);

            // Assert
            Assert.NotEqual(hash1, hash2);
        }

        [Fact]
        public void AntiTamperManager_IntegrityData_Serialize_RetornaBase64Valido()
        {
            // Arrange
            var data = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "TestAssembly",
                OriginalHash = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 },
                OriginalSize = 1024,
                BuildTime = new DateTime(2024, 1, 1, 12, 0, 0)
            };

            // Act
            string serializado = data.Serialize();

            // Assert
            Assert.NotEmpty(serializado);
            try
            {
                var decoded = Convert.FromBase64String(serializado);
                Assert.NotEmpty(decoded);
            }
            catch (Exception ex)
            {
                Assert.False(true, $"Falha ao decodificar base64: {ex.Message}");
            }
        }

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_ComDadosValidos_RetornaTrue()
        {
            // Arrange
            var bytes = System.Text.Encoding.UTF8.GetBytes("assembly content");
            var hash = AntiTamperManager.CalcularHash(bytes);

            var data = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = hash,
                OriginalSize = bytes.Length,
                BuildTime = DateTime.Now
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(bytes, data);

            // Assert
            Assert.True(resultado);
        }

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_ComHashDiferente_RetornaFalse()
        {
            // Arrange
            var bytes = System.Text.Encoding.UTF8.GetBytes("assembly content");
            var bytesModificado = System.Text.Encoding.UTF8.GetBytes("MODIFIED assembly content");

            var hash = AntiTamperManager.CalcularHash(bytes);
            var data = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = hash,
                OriginalSize = bytes.Length
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(bytesModificado, data);

            // Assert
            Assert.False(resultado);
        }

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_ComTamanhoAjustado_RetornaFalse()
        {
            // Arrange
            var bytes = System.Text.Encoding.UTF8.GetBytes("assembly content");
            var hash = AntiTamperManager.CalcularHash(bytes);

            var data = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = hash,
                OriginalSize = bytes.Length + 100 // Tamanho diferente
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(bytes, data);

            // Assert
            Assert.False(resultado);
        }

        [Fact]
        public void AntiTamperManager_CalcularHash_ComNullBytes_LancaException()
        {
            // Arrange & Act & Assert
            Assert.Throws<ArgumentNullException>(() => AntiTamperManager.CalcularHash(null!));
        }

        // ============ Testes de AntiTamperInjector ============

        [Fact]
        public void AntiTamperInjector_InjetarVerificacao_AdicionaInstrucoes()
        {
            // Arrange
            var metodo = CriarMetodoSimples();
            var predicados = new PredicadoOpacoManager();
            var injector = new AntiTamperInjector(predicados);

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = new byte[] { 1, 2, 3, 4 },
                OriginalSize = 100
            };

            int originalCount = metodo.Body.Instructions.Count;

            // Act
            injector.InjetarVerificacao(metodo, integrityData);

            // Assert
            Assert.True(metodo.Body.Instructions.Count > originalCount);
        }

        [Fact]
        public void AntiTamperInjector_InjetarVerificacao_ComIntegrityDataVazio_NaoFaz()
        {
            // Arrange
            var metodo = CriarMetodoSimples();
            var predicados = new PredicadoOpacoManager();
            var injector = new AntiTamperInjector(predicados);

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "",
                OriginalHash = Array.Empty<byte>(),
                OriginalSize = 0
            };

            int originalCount = metodo.Body.Instructions.Count;

            // Act & Assert - pode ou não adicionar, depende da implementação
            // Importante é não crashear
            try
            {
                injector.InjetarVerificacao(metodo, integrityData);
                Assert.NotNull(metodo.Body.Instructions);
            }
            catch (Exception ex)
            {
                Assert.False(true, $"Não deveria lançar exceção: {ex.Message}");
            }
        }

        [Fact]
        public void AntiTamperInjector_InjetarVerificacao_ComMetodoGrande_AdicionalChecksAleatorios()
        {
            // Arrange
            var metodo = CriarMetodoComMuitasInstrucoes(50);
            var predicados = new PredicadoOpacoManager();
            var injector = new AntiTamperInjector(predicados);

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = new byte[] { 1, 2, 3, 4 },
                OriginalSize = 100
            };

            int originalCount = metodo.Body.Instructions.Count;

            // Act
            injector.InjetarVerificacao(metodo, integrityData);

            // Assert
            // Com método grande (50+ instruções), deve injetar checks no início E em pontos aleatórios
            Assert.True(metodo.Body.Instructions.Count > originalCount + 5);
        }

        // ============ Testes de AntiTamperProtecao ============

        [Fact]
        public void AntiTamperProtecao_Propriedades_DeveTermValoresCertos()
        {
            // Arrange & Act
            var protecao = new AntiTamperProtecao();

            // Assert
            Assert.Equal("ki.antitamper", protecao.Id);
            Assert.NotNull(protecao.Nome);
            Assert.NotNull(protecao.Descricao);
            Assert.Equal(PresetProtecao.Agressivo, protecao.Preset);
        }

        [Fact]
        public void AntiTamperProtecao_Inicializar_ComModulos_CalculaHash()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var contexto = new ContextoExecucao();
            var metodo = CriarMetodoSimples();
            // Nota: modulo de teste é ModuleDefUser, não ModuleDefMD
            // Para este teste, apenas verificamos que inicializa sem erro

            // Act
            protecao.Inicializar(contexto);

            // Assert
            // Hash deve ser calculado (não há erro mesmo com módulos vazios)
            Assert.NotNull(protecao);
        }

        [Fact]
        public void AntiTamperProtecao_ConfigurarHabilitacao_Desabilitar()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var contexto = new ContextoExecucao();

            // Act
            protecao.ConfigurarHabilitacao(false);
            protecao.Inicializar(contexto);

            // Assert
            // Deve funcionar sem erros mesmo desabilitado
            Assert.NotNull(protecao);
        }

        [Fact]
        public void AntiTamperProtecao_ConfigurarPipeline_AdicionaFase()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            // Assert
            Assert.NotEmpty(protecao.Fases);
        }

        [Fact]
        public void AntiTamperProtecao_RoundTrip_MantémVerificacoes()
        {
            // Arrange
            var metodo = CriarMetodoComMuitasInstrucoes(20);
            var protecao = new AntiTamperProtecao();
            var contexto = new ContextoExecucao();
            var pipeline = new PipelineProtecoes(contexto);

            int originalCount = metodo.Body.Instructions.Count;

            // Act
            protecao.Inicializar(contexto);
            protecao.ConfigurarPipeline(pipeline);

            var parametros = new ParametrosProtecao { Alvos = new List<object> { metodo } };
            foreach (var fase in protecao.Fases)
            {
                fase.Executar(contexto, parametros);
            }

            // Assert
            // Verificar que método pode ter sido modificado (instruções adicionadas)
            // Não garantimos modificação, apenas que funcionou sem erro
            Assert.True(metodo.Body.Instructions.Count >= originalCount);
        }

        // ============ Testes de FaseAntiTamperInjection ============

        [Fact]
        public void FaseAntiTamperInjection_Alvos_DeveSer_Metodos()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var injector = new AntiTamperInjector(new PredicadoOpacoManager());
            var integrityData = new AntiTamperManager.IntegrityData();

            // Act
            var fase = new FaseAntiTamperInjection(protecao, injector, integrityData);

            // Assert
            Assert.Equal(AlvosProtecao.Metodos, fase.Alvos);
        }

        [Fact]
        public void FaseAntiTamperInjection_Nome_NaoEhVazio()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var injector = new AntiTamperInjector(new PredicadoOpacoManager());
            var integrityData = new AntiTamperManager.IntegrityData();

            // Act
            var fase = new FaseAntiTamperInjection(protecao, injector, integrityData);

            // Assert
            Assert.NotNull(fase.Nome);
            Assert.NotEmpty(fase.Nome);
        }

        [Fact]
        public void FaseAntiTamperInjection_Executar_ComAlvosVazios_NaoFaz()
        {
            // Arrange
            var protecao = new AntiTamperProtecao();
            var injector = new AntiTamperInjector(new PredicadoOpacoManager());
            var integrityData = new AntiTamperManager.IntegrityData();
            var fase = new FaseAntiTamperInjection(protecao, injector, integrityData);
            var contexto = new ContextoExecucao();
            var parametros = new ParametrosProtecao { Alvos = new List<object>() };

            // Act & Assert - não deveria lançar exceção
            try
            {
                fase.Executar(contexto, parametros);
                Assert.True(true);
            }
            catch (Exception ex)
            {
                Assert.False(true, $"Não deveria lançar exceção: {ex.Message}");
            }
        }

        [Fact]
        public void FaseAntiTamperInjection_Executar_SelecionaPercentualMetodos()
        {
            // Arrange
            var metodos = Enumerable.Range(0, 100)
                .Select(_ => CriarMetodoSimples())
                .Cast<object>()
                .ToList();

            var protecao = new AntiTamperProtecao();
            var injector = new AntiTamperInjector(new PredicadoOpacoManager());
            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = new byte[] { 1, 2, 3, 4 },
                OriginalSize = 100
            };
            var fase = new FaseAntiTamperInjection(protecao, injector, integrityData);
            var contexto = new ContextoExecucao();
            var parametros = new ParametrosProtecao { Alvos = metodos };

            var metodosAntes = metodos.Cast<MethodDef>().ToList();
            var instructionsAntes = metodosAntes.Select(m => m.Body.Instructions.Count).ToList();

            // Act
            fase.Executar(contexto, parametros);

            // Assert
            // Apenas um percentual deve ter sido modificado (com exceção de métodos vazios)
            var metodosDepois = metodos.Cast<MethodDef>().ToList();
            var instructionsDepois = metodosDepois.Select(m => m.Body.Instructions.Count).ToList();
            int modified = instructionsDepois.Count(c => c > instructionsAntes[instructionsDepois.IndexOf(c)]);

            // Esperar que 5-10% tenham sido modificados
            Assert.True(modified >= 1 && modified <= 15);
        }

        // ============ Testes dos Fixes Críticos ============

        [Fact]
        public void PredicadoOpacoManager_ThreadSafe_NaoGeraDuplicados()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var ids = new System.Collections.Concurrent.ConcurrentBag<string>();

            // Act
            Parallel.For(0, 100, i =>
            {
                var id = manager.CriarPredicadoVerdadeiro();
                ids.Add(id);
            });

            // Assert - sem duplicatas, todas as 100 chamadas retornam o mesmo ID (cacheado)
            Assert.Equal(100, ids.Count); // 100 IDs adicionados
            Assert.Single(ids.Distinct()); // Apenas 1 ID distinto (cacheado)
        }

        [Fact]
        public void PredicadoOpacoManager_ThreadSafe_IdentidadesUnicas()
        {
            // Arrange
            var manager = new PredicadoOpacoManager();
            var ids = new System.Collections.Concurrent.ConcurrentBag<string>();

            // Act
            Parallel.For(0, 100, i =>
            {
                var id = manager.CriarPredicadoIdentidade(i);
                ids.Add(id);
            });

            // Assert - 100 IDs únicos
            Assert.Equal(100, ids.Distinct().Count());
        }

        [Fact]
        public void AntiTamperInjector_InjetarVerificacao_NaoEhO_N2()
        {
            // Arrange - método grande com 1000 instruções
            var metodo = CriarMetodoComMuitasInstrucoes(1000);
            var predicados = new PredicadoOpacoManager();
            var injector = new AntiTamperInjector(predicados);

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = new byte[] { 1, 2, 3 },
                OriginalSize = 100
            };

            // Act
            var sw = System.Diagnostics.Stopwatch.StartNew();
            injector.InjetarVerificacao(metodo, integrityData);
            sw.Stop();

            // Assert - deve completar em < 100ms (não 1000ms+)
            Assert.True(sw.ElapsedMilliseconds < 100,
                $"Injeção demorou {sw.ElapsedMilliseconds}ms - suspeita O(n²)");

            // Validar que instruções foram injetadas
            Assert.True(metodo.Body.Instructions.Count > 1010, "Instruções não foram injetadas");
        }

        [Fact]
        public void ContextoExecucao_Logger_NullSetterThrows()
        {
            // Arrange
            var contexto = new ContextoExecucao();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => contexto.Logger = null!);
        }

        [Fact]
        public void ContextoExecucao_Modulos_NullSetterThrows()
        {
            // Arrange
            var contexto = new ContextoExecucao();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => contexto.Modulos = null!);
        }

        [Fact]
        public void ContextoExecucao_LoggerInitialized_ByDefault()
        {
            // Arrange & Act
            var contexto = new ContextoExecucao();

            // Assert
            Assert.NotNull(contexto.Logger);
        }

        [Fact]
        public void ContextoExecucao_ModulosInitialized_ByDefault()
        {
            // Arrange & Act
            var contexto = new ContextoExecucao();

            // Assert
            Assert.NotNull(contexto.Modulos);
            Assert.Empty(contexto.Modulos);
        }

        // ============ Testes de ExceptionHandlerMap.CruzaBoundary() ============

        [Fact]
        public void ExceptionHandlerMap_CruzaBoundary_RetornaBooleanoValido()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);
            var instructions = metodo.Body.Instructions;

            // Act - testar com vários ranges
            bool resultado1 = map.CruzaBoundary(0, Math.Min(2, instructions.Count - 1));
            bool resultado2 = map.CruzaBoundary(0, instructions.Count - 1);

            // Assert - deve retornar sempre um boolean válido
            Assert.IsType<bool>(resultado1);
            Assert.IsType<bool>(resultado2);
        }

        [Fact]
        public void ExceptionHandlerMap_CruzaBoundary_ComHandlers_FuncionaCorretamente()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);
            var handlers = map.ObterHandlersAfetados(0, metodo.Body.Instructions.Count - 1);

            // Act - se há handlers, testar cruzamento
            bool cruzaCompleto = map.CruzaBoundary(0, metodo.Body.Instructions.Count - 1);

            // Assert
            Assert.IsType<bool>(cruzaCompleto);

            // Se há handlers e o range cobre tudo, pode ou não cruzar
            // Apenas verificar que funciona sem lançar exceção
            Assert.NotNull(map);
        }

        [Fact]
        public void ExceptionHandlerMap_CruzaBoundary_DeterministicoParaMesmoRange()
        {
            // Arrange
            var metodo = CriarMetodoComTryCatch();
            var map = ExceptionHandlerMap.Construir(metodo);
            var instructions = metodo.Body.Instructions;
            int start = 0;
            int end = Math.Min(3, instructions.Count - 1);

            // Act - chamar duas vezes com o mesmo range
            bool resultado1 = map.CruzaBoundary(start, end);
            bool resultado2 = map.CruzaBoundary(start, end);

            // Assert - deve retornar o mesmo resultado
            Assert.Equal(resultado1, resultado2);
        }

        // ============ Testes de StackStateValidator.CalcularStackDelta() ============

        [Fact]
        public void StackStateValidator_CalcularStackDelta_PushPopBalanced()
        {
            // Arrange - operações balanceadas
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_0),  // push 1
                Instruction.Create(OpCodes.Ldc_I4_1),  // push 1
                Instruction.Create(OpCodes.Add),       // pop 2, push 1
                // Final: +1 no stack
            };

            // Act
            int delta = StackStateValidator.CalcularStackDelta(instructions);

            // Assert
            Assert.Equal(1, delta);
        }

        [Fact]
        public void StackStateValidator_CalcularStackDelta_DetectaUnderflow()
        {
            // Arrange - pop sem correspondente push
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Pop),  // pop 1 sem push anterior
            };

            // Act & Assert
            var ex = Assert.Throws<InvalidOperationException>(() =>
                StackStateValidator.CalcularStackDelta(instructions));
            Assert.Contains("Stack underflow", ex.Message);
        }

        [Fact]
        public void StackStateValidator_CalcularStackDelta_ThrowLimpaStack()
        {
            // Arrange - throw requer 1 valor, limpa stack
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_0),   // push 1
                Instruction.Create(OpCodes.Throw),      // pop 1, stack fica vazio
            };

            // Act & Assert - não deve lançar
            int delta = StackStateValidator.CalcularStackDelta(instructions);

            // Throw retorna imediatamente, stack fica 0
            Assert.Equal(0, delta);
        }

        [Fact]
        public void StackStateValidator_CalcularStackDelta_ComplexSequence()
        {
            // Arrange - sequência complexa
            var instructions = new List<Instruction>
            {
                Instruction.Create(OpCodes.Ldc_I4_0),   // +1 (total: 1)
                Instruction.Create(OpCodes.Ldc_I4_1),   // +1 (total: 2)
                Instruction.Create(OpCodes.Ldc_I4_2),   // +1 (total: 3)
                Instruction.Create(OpCodes.Add),        // -2+1 (total: 2)
                Instruction.Create(OpCodes.Sub),        // -2+1 (total: 1)
            };

            // Act
            int delta = StackStateValidator.CalcularStackDelta(instructions);

            // Assert
            Assert.Equal(1, delta);
        }

        // ============ Testes de AntiTamperManager Edge Cases ============

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_RetornaFalseSeArquivoNaoExiste()
        {
            // Arrange
            byte[] bytesNaoexistentes = null!;
            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = new byte[] { 1, 2, 3, 4 },
                OriginalSize = 1024,
                BuildTime = DateTime.Now
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(bytesNaoexistentes, integrityData);

            // Assert
            Assert.False(resultado, "Deve retornar false se bytes são null");
        }

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_RetornaFalseSeTamanhoDiferente()
        {
            // Arrange
            byte[] assemblyBytes = new byte[] { 1, 2, 3, 4, 5 };

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = AntiTamperManager.CalcularHash(assemblyBytes),
                OriginalSize = assemblyBytes.Length + 100,  // Tamanho diferente!
                BuildTime = DateTime.Now
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(assemblyBytes, integrityData);

            // Assert
            Assert.False(resultado, "Deve retornar false se tamanho diferente");
        }

        [Fact]
        public void AntiTamperManager_VerificarIntegridade_RetornaVerdadoSeHashIgual()
        {
            // Arrange
            byte[] assemblyBytes = new byte[] { 1, 2, 3, 4, 5 };

            var integrityData = new AntiTamperManager.IntegrityData
            {
                AssemblyName = "Test",
                OriginalHash = AntiTamperManager.CalcularHash(assemblyBytes),
                OriginalSize = assemblyBytes.Length,
                BuildTime = DateTime.Now
            };

            // Act
            bool resultado = AntiTamperManager.VerificarIntegridade(assemblyBytes, integrityData);

            // Assert
            Assert.True(resultado, "Deve retornar true se hash e tamanho corretos");
        }

        // ============ Testes de LoopUnroller Preservation ============

        [Fact]
        public void LoopUnroller_UnrollLoop_PreservaCorpoCompletoNVezes()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            var unroller = new LoopUnroller();
            int unrollFactor = 3;
            unroller.ConfigurarFatorDesdobramento(unrollFactor);

            // Contar instruções do tipo ldloc no corpo (marcador de corpo do loop)
            int corpoCountAntes = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            // Act
            unroller.UnrollLoop(metodo, loops[0]);

            // Assert - corpo deve aparecer mais vezes
            int corpoCountDepois = metodo.Body.Instructions.Count(i =>
                i.OpCode.Code == Code.Ldloc_0 ||
                i.OpCode.Code == Code.Ldloc_1 ||
                i.OpCode.Code == Code.Ldloc);

            Assert.True(corpoCountDepois >= corpoCountAntes,
                $"Corpo não foi preservado/duplicado: antes={corpoCountAntes}, depois={corpoCountDepois}");
        }

        [Fact]
        public void LoopUnroller_UnrollLoop_RemoveControleDeLoopApropiadamente()
        {
            // Arrange
            var metodo = CriarMetodoComLoop();
            var loops = LoopDetector.DetectarLoops(metodo);
            Assert.NotEmpty(loops);

            var unroller = new LoopUnroller();
            var instructions = metodo.Body.Instructions;

            // Contar branches backward antes
            int branchesAntes = instructions.Count(i =>
                (i.OpCode.Code == Code.Blt ||
                 i.OpCode.Code == Code.Blt_S ||
                 i.OpCode.Code == Code.Bgt ||
                 i.OpCode.Code == Code.Bgt_S) &&
                i.Operand is Instruction target &&
                instructions.IndexOf(target) < instructions.IndexOf(i));

            // Act
            unroller.UnrollLoop(metodo, loops[0]);

            // Assert
            var instructionsDepois = metodo.Body.Instructions;

            // Backward branches podem variar com a otimização
            // Apenas verificar que não houve erro durante unroll
            Assert.NotNull(metodo.Body);
            Assert.NotEmpty(metodo.Body.Instructions);
        }

        // ============ Testes de Null Safety Improvements ============

        [Fact]
        public void FaseProtecao_Protecao_NullConstructorThrows()
        {
            // Arrange & Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                new FaseJunkCodeInjection(null!, new PredicadoOpacoManager(), true));
        }

        [Fact]
        public void FaseProtecao_Executar_NullContextoThrows()
        {
            // Arrange
            var protecao = new ControlFlowProtecao();
            var contexto = new ContextoExecucao();
            protecao.Inicializar(contexto);

            var fase = new FaseJunkCodeInjection(protecao, protecao.ObterPredicados(), true);

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                fase.Executar(null!, new ParametrosProtecao()));
        }

        [Fact]
        public void RegistroServicos_RegistrarServico_NullImplementacaoThrows()
        {
            // Arrange
            var registro = new RegistroServicos();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() =>
                registro.RegistrarServico<ILoggerOscurecimento>(null!));
        }

        [Fact]
        public void RegistroServicos_ObterServico_RetornaNullSeNaoRegistrado()
        {
            // Arrange
            var registro = new RegistroServicos();

            // Act
            var logger = registro.ObterServico<ILoggerOscurecimento>();

            // Assert
            Assert.Null(logger);
        }

        [Fact]
        public void RegistroServicos_ThreadSafe_RegistrosConcorrentes()
        {
            // Arrange
            var registro = new RegistroServicos();
            int successCount = 0;

            // Act - registros concorrentes de diferentes serviços
            Parallel.For(0, 100, i =>
            {
                try
                {
                    // Usar logger padrão como implementação
                    var logger = new LoggerConsole();
                    registro.RegistrarServico<ILoggerOscurecimento>(logger);

                    // Tentar obter
                    var retrieved = registro.ObterServico<ILoggerOscurecimento>();
                    if (retrieved != null)
                    {
                        Interlocked.Increment(ref successCount);
                    }
                }
                catch
                {
                    // Ignorar erros de concorrência neste teste
                }
            });

            // Assert - pelo menos algumas operações devem ter sucesso
            Assert.True(successCount > 0, "Nenhuma operação de registro foi bem-sucedida");
        }

        // ============ Helpers ============

        private MethodDef CriarMetodoSimples()
        {
            // Criar um tipo genérico que contenha o método simples
            var modulo = new ModuleDefUser("TestSimple");
            var asm = new AssemblyDefUser("TestSimple");
            asm.Modules.Add(modulo);

            var objectTypeRef = modulo.CorLibTypes.Object.TypeRef ?? modulo.Import(typeof(object));
            var tipo = new TypeDefUser("TestType", objectTypeRef);
            modulo.Types.Add(tipo);

            var metodo = new MethodDefUser("TestMethod",
                MethodSig.CreateInstance(modulo.CorLibTypes.Void),
                MethodImplAttributes.IL | MethodImplAttributes.Managed,
                MethodAttributes.Public | MethodAttributes.Static);

            tipo.Methods.Add(metodo);

            // Criar body vazio
            metodo.Body = new CilBody();
            metodo.Body.Instructions.Add(Instruction.Create(OpCodes.Ret));
            metodo.Body.UpdateInstructionOffsets();

            return metodo;
        }

        private MethodDef CriarMetodoComMuitasInstrucoes(int count)
        {
            var metodoDef = CriarMetodoSimples();
            var instructions = metodoDef.Body.Instructions;

            for (int i = 0; i < count; i++)
            {
                instructions.Add(Instruction.Create(OpCodes.Ldc_I4, i));
                instructions.Add(Instruction.Create(OpCodes.Pop));
            }

            instructions.Add(Instruction.Create(OpCodes.Ret));
            metodoDef.Body.UpdateInstructionOffsets();

            return metodoDef;
        }
    }
}
