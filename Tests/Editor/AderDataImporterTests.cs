using System;
using System.Linq;
using AderHighlightingSystem.Models;
using AderHighlightingSystem.Repositories;
using AderHighlightingSystem.Services;
using NUnit.Framework;

namespace StarCooperation.Tests
{
    public class AderDataImporterTests
    {
        private const string Header = "Ader ID;Pfad ID;Name Komponente VON;Von Komponente;Von Stecker;Von PIN;Trennstelle;Trennstelle Pin;Zu Stecker;ZU PIN;Zu Komponente;Name Komponente ZU;Signal;Querschnitt;Farbe;Terminal\n";
        private const string Id1 = "11111111-1111-1111-1111-111111111111_AA";
        private const string Id2 = "22222222-2222-2222-2222-222222222222_AA";
        private const string Id3 = "33333333-3333-3333-3333-333333333333_AB";
        private const string Id4 = "44444444-4444-4444-4444-444444444444_AC";
        private const string Row1 = Id1 + ";AA;Alpha;A1;A1.X1;1;;;A2.X1;2;A2;Beta;Signal1;0,5;VT;\n";
        private const string Row2 = Id2 + ";AA;Alpha;A1;A1.X1;3;;;A2.X1;4;A2;Beta;Signal2;;BNWH;\n";
        private const string Row3 = Id3 + ";AB;Alpha;A1;A1.X1;5;;;Z3.X1;6;Z3;;Signal3;0,75;BU;\n";
        private const string Row4 = Id4 + ";AC;Beta;A2;A2.X1;7;;;Z3.X2;8;Z3;;Signal4;1,5;RD;\n";

        [Test]
        public void ImportRetainsIndividualWiresAndPathGrouping()
        {
            var importer = new AderDataImporter();
            var models = importer.ImportAusText(Header + Row1 + Row2);
            var repository = new AderRepository();
            repository.Laden(models);

            Assert.AreEqual(2, models.Count);
            Assert.AreEqual(Guid.Parse(Id1.Substring(0, 36)), models[Id1].Id);
            Assert.AreEqual("Signal2", repository.Abrufen(Id2).Signal);
            Assert.AreEqual(2, repository.AdernImPfad("AA").Count);
            Assert.AreEqual(1, repository.AlleVerfügbarenPfade().Count);
            Assert.IsNull(models[Id2].Querschnitt);
            Assert.AreEqual("VT", models[Id1].Farbe);
            Assert.IsEmpty(models[Id1].GeometrieListe);
        }

        [Test]
        public void ComponentPreviewIncludesBothDirectionsAndOnlyItsOwnBranches()
        {
            var catalog = DiagramAderCatalog.AusCsv(Header + Row1 + Row2 + Row3 + Row4);
            CollectionAssert.AreEquivalent(new[] { Id1, Id2, Id3 }, catalog.AnKomponente("Alpha").Select(w => w.Id));
            CollectionAssert.AreEquivalent(new[] { Id1, Id2, Id4 }, catalog.AnKomponente(" beta ").Select(w => w.Id));
            Assert.IsEmpty(catalog.AnKomponente("Unknown"));
        }

        [Test]
        public void SharedZGroupIncludesBothSidesAndDirectWires()
        {
            var importer = new AderDataImporter();
            importer.ImportAusText(Header + Row1 + Row2 + Row3 + Row4);
            var forward = importer.Katalog.ZwischenKomponenten("Alpha", "Beta");
            var reverse = importer.Katalog.ZwischenKomponenten("Beta", "Alpha");

            CollectionAssert.AreEquivalent(new[] { Id1, Id2, Id3, Id4 }, forward.Select(a => a.Id));
            CollectionAssert.AreEqual(forward.Select(a => a.Id), reverse.Select(a => a.Id));
        }

        [Test]
        public void QuotedFieldsAreParsed()
        {
            var importer = new AderDataImporter();
            var models = importer.ImportAusText(Header + Row1.Replace("Signal1", "\"Signal; \"\"1\"\"\""));
            Assert.AreEqual("Signal; \"1\"", models[Id1].Signal);
        }

        [Test]
        public void DuplicateIdsAndInvalidCrossSectionsAreRejected()
        {
            var importer = new AderDataImporter();
            Assert.Throws<AderImportException>(() => importer.ImportAusText(Header + Row1 + Row1));
            Assert.Throws<AderImportException>(() => importer.ImportAusText(Header + Row1.Replace("0,5", "invalid")));
            Assert.Throws<AderImportException>(() => importer.ImportAusText(Header + Row1.Replace("0,5", "0")));
        }

        [Test]
        public void IdMustMatchThePath()
        {
            var importer = new AderDataImporter();
            Assert.Throws<AderImportException>(() => importer.ImportAusText(Header + Row1.Replace(";AA;", ";AB;")));
        }

        [Test]
        public void TableCellsUseIndividualWireValuesAndEmptyOptionalFields()
        {
            var models = new AderDataImporter().ImportAusText(Header + Row1 + Row2);
            Assert.AreEqual("Signal1", AderTableRow.GetValue(models[Id1], AderTableColumn.Signal));
            Assert.AreEqual("Signal2", AderTableRow.GetValue(models[Id2], AderTableColumn.Signal));
            Assert.AreEqual(Id2, AderTableRow.GetValue(models[Id2], AderTableColumn.AderId));
            Assert.AreEqual("0.5", AderTableRow.GetValue(models[Id1], AderTableColumn.Querschnitt));
            Assert.AreEqual("", AderTableRow.GetValue(models[Id2], AderTableColumn.Querschnitt));
            Assert.AreEqual("", AderTableRow.GetValue(new AderModel(), AderTableColumn.Signal));
        }

        [Test]
        public void TableDerivesComponentNameFromDiagramToggle()
        {
            Assert.IsTrue(DiagramAderTable.TryGetNameFromToggle("Diagram_Engine management control unit (MCM)", out var name));
            Assert.AreEqual("Engine management control unit (MCM)", name);
            Assert.IsFalse(DiagramAderTable.TryGetNameFromToggle("Other_Engine", out _));
            Assert.IsFalse(DiagramAderTable.TryGetNameFromToggle("Diagram_ ", out _));
            Assert.IsFalse(DiagramAderTable.TryGetNameFromToggle(null, out _));
        }
    }
}
