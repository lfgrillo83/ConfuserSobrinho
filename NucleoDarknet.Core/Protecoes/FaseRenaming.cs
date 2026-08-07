using System;
using System.Collections.Generic;
using NucleoDarknet.Core.API;

namespace NucleoDarknet.Core.Protecoes
{
    /// <summary>
    /// Fase de renaming: executa a renomeação de símbolos
    /// Processa alvos (módulos, tipos, métodos, campos) e os renomeia
    /// </summary>
    public abstract class FaseRenaming : FaseProtecao
    {
        protected TabelaRenaming Tabela { get; }

        public FaseRenaming(ProtecaoBase protecao, TabelaRenaming tabela)
            : base(protecao)
        {
            Tabela = tabela ?? throw new ArgumentNullException(nameof(tabela));
        }

        /// <summary>
        /// Executa a renomeação para um alvo específico
        /// </summary>
        protected override void ExecutarInterno(ContextoExecucao contexto, ParametrosProtecao parametros)
        {
            if (parametros?.Alvos == null)
                return;

            int processados = 0;
            foreach (var alvo in parametros.Alvos)
            {
                contexto.VerificarCancelamento();
                RenomearSimbolo(alvo, contexto);
                processados++;
            }

            contexto.Logger.Debug($"Fase {Nome}: {processados} símbolos processados");
        }

        /// <summary>
        /// Implementar em subclasses para cada tipo de símbolo
        /// </summary>
        protected abstract void RenomearSimbolo(object alvo, ContextoExecucao contexto);

        /// <summary>
        /// Obtém o nome original de um símbolo (implementar em subclasses)
        /// </summary>
        protected abstract string ObterNomeOriginal(object simbolo);

        /// <summary>
        /// Define o novo nome em um símbolo (implementar em subclasses)
        /// </summary>
        protected abstract void DefinirNovoNome(object simbolo, string novoNome);
    }

    /// <summary>
    /// Fase de renaming para tipos (classes, structs, interfaces)
    /// </summary>
    public class FaseRenamingTipos : FaseRenaming
    {
        public override AlvosProtecao Alvos => AlvosProtecao.Tipos;
        public override string Nome => "Renaming de Tipos";

        public FaseRenamingTipos(ProtecaoBase protecao, TabelaRenaming tabela)
            : base(protecao, tabela)
        {
        }

        protected override void RenomearSimbolo(object alvo, ContextoExecucao contexto)
        {
            // Placeholder - será implementado na Semana 3 com dnlib
            if (alvo is dnlib.DotNet.ITypeDefOrRef tipoDef)
            {
                string original = ObterNomeOriginal(alvo);
                string novo = Tabela.GerarERegistrar(alvo, original, "Type");
                DefinirNovoNome(alvo, novo);
                contexto.Logger.Debug($"Tipo renomeado: {original} → {novo}");
            }
        }

        protected override string ObterNomeOriginal(object simbolo)
        {
            return (simbolo as dnlib.DotNet.ITypeDefOrRef)?.Name?.String ?? "unknown";
        }

        protected override void DefinirNovoNome(object simbolo, string novoNome)
        {
            if (simbolo is dnlib.DotNet.TypeDef typeDef)
            {
                typeDef.Name = novoNome;
            }
        }
    }

    /// <summary>
    /// Fase de renaming para métodos
    /// </summary>
    public class FaseRenamingMetodos : FaseRenaming
    {
        public override AlvosProtecao Alvos => AlvosProtecao.Metodos;
        public override string Nome => "Renaming de Métodos";

        public FaseRenamingMetodos(ProtecaoBase protecao, TabelaRenaming tabela)
            : base(protecao, tabela)
        {
        }

        protected override void RenomearSimbolo(object alvo, ContextoExecucao contexto)
        {
            // Placeholder - será implementado na Semana 3 com dnlib
            if (alvo is dnlib.DotNet.MethodDef metodoDef)
            {
                string original = ObterNomeOriginal(alvo);
                string novo = Tabela.GerarERegistrar(alvo, original, "Method");
                DefinirNovoNome(alvo, novo);
                contexto.Logger.Debug($"Método renomeado: {original} → {novo}");
            }
        }

        protected override string ObterNomeOriginal(object simbolo)
        {
            return (simbolo as dnlib.DotNet.MethodDef)?.Name?.String ?? "unknown";
        }

        protected override void DefinirNovoNome(object simbolo, string novoNome)
        {
            if (simbolo is dnlib.DotNet.MethodDef metodoDef)
            {
                metodoDef.Name = novoNome;
            }
        }
    }

    /// <summary>
    /// Fase de renaming para campos (fields)
    /// </summary>
    public class FaseRenamingCampos : FaseRenaming
    {
        public override AlvosProtecao Alvos => AlvosProtecao.Campos;
        public override string Nome => "Renaming de Campos";

        public FaseRenamingCampos(ProtecaoBase protecao, TabelaRenaming tabela)
            : base(protecao, tabela)
        {
        }

        protected override void RenomearSimbolo(object alvo, ContextoExecucao contexto)
        {
            // Placeholder - será implementado na Semana 3 com dnlib
            if (alvo is dnlib.DotNet.FieldDef campoDef)
            {
                string original = ObterNomeOriginal(alvo);
                string novo = Tabela.GerarERegistrar(alvo, original, "Field");
                DefinirNovoNome(alvo, novo);
                contexto.Logger.Debug($"Campo renomeado: {original} → {novo}");
            }
        }

        protected override string ObterNomeOriginal(object simbolo)
        {
            return (simbolo as dnlib.DotNet.FieldDef)?.Name?.String ?? "unknown";
        }

        protected override void DefinirNovoNome(object simbolo, string novoNome)
        {
            if (simbolo is dnlib.DotNet.FieldDef campoDef)
            {
                campoDef.Name = novoNome;
            }
        }
    }
}
