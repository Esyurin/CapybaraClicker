using System.IO;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Persistence;
using GameAtlas.Models;
using NUnit.Framework;

namespace GameAtlas.Tests
{
    // 프로젝트·컬렉션·레퍼런스 저장과 다시 읽기를 확인하는 테스트
    public sealed class WorkspaceServiceTests
    {
        private string _directory;

        [SetUp]
        public void SetUp()
        {
            // 테스트마다 빈 임시 폴더를 쓴다
            _directory = Path.Combine(Path.GetTempPath(), "GameAtlasTests", Path.GetRandomFileName());
            Directory.CreateDirectory(_directory);
        }

        [TearDown]
        public void TearDown()
        {
            Directory.Delete(_directory, true);
        }

        [Test]
        public void CreateProject_AddsDefaultCollection()
        {
            WorkspaceService service = CreateService();

            Project project = service.CreateProject("  RPG  ");

            Assert.AreEqual("RPG", project.Name);
            Assert.AreEqual(1, project.Collections.Count);
            Assert.AreEqual(WorkspaceService.DefaultCollectionName, project.Collections[0].Name);
        }

        [Test]
        public void AddReference_RejectsDuplicateInSameCollection_AllowsOtherCollection()
        {
            WorkspaceService service = CreateService();
            Project project = service.CreateProject("P");
            Collection first = project.Collections[0];
            Collection second = service.CreateCollection(project.Id, "UI");

            bool added = service.AddReference(project.Id, first.Id, ReferenceFactory.ForGame(10, "Game", "co1", null, false));
            bool duplicate = service.AddReference(project.Id, first.Id, ReferenceFactory.ForGame(10, "Game", "co1", null, false));
            bool other = service.AddReference(project.Id, second.Id, ReferenceFactory.ForGame(10, "Game", "co1", null, false));

            Assert.IsTrue(added);
            Assert.IsFalse(duplicate);
            Assert.IsTrue(other);
        }

        [Test]
        public void Data_PersistsAcrossReload()
        {
            // 저장한 뒤 새 서비스로 다시 읽는다
            WorkspaceService service = CreateService();
            Project project = service.CreateProject("P");
            MediaAsset media = new MediaAsset { Kind = MediaKind.Artwork, ImageId = "ar1", GameId = 3, GameName = "G" };
            service.AddReference(project.Id, project.Collections[0].Id, ReferenceFactory.ForImage(media, "https://www.igdb.com/games/g", false));
            Reference saved = project.Collections[0].References[0];
            service.UpdateReferenceNotes(project.Id, project.Collections[0].Id, saved.Id, "memo", WorkspaceService.ParseTags("UI, #전투, ui"));

            WorkspaceService reloaded = CreateService();

            Reference loaded = reloaded.Projects[0].Collections[0].References[0];
            Assert.AreEqual(ReferenceType.Image, loaded.Type);
            Assert.AreEqual(MediaKind.Artwork, loaded.ImageKind);
            Assert.AreEqual("memo", loaded.Memo);
            CollectionAssert.AreEqual(new[] { "UI", "전투" }, loaded.Tags);
        }

        [Test]
        public void DeleteReference_RemovesIt()
        {
            WorkspaceService service = CreateService();
            Project project = service.CreateProject("P");
            string collectionId = project.Collections[0].Id;
            service.AddReference(project.Id, collectionId, ReferenceFactory.ForGame(1, "G", null, null, false));

            service.DeleteReference(project.Id, collectionId, project.Collections[0].References[0].Id);

            Assert.AreEqual(0, CreateService().Projects[0].Collections[0].References.Count);
        }

        [Test]
        public void CorruptedFile_StartsEmptyAndKeepsBackup()
        {
            File.WriteAllText(Path.Combine(_directory, "workspace.json"), "{ broken");

            WorkspaceService service = CreateService();

            Assert.AreEqual(0, service.Projects.Count);
            Assert.IsNotNull(service.LastError);
            Assert.AreEqual(1, Directory.GetFiles(_directory, "workspace.json.corrupt-*").Length);
        }

        // 임시 폴더를 쓰는 서비스를 만들고 읽는다
        private WorkspaceService CreateService()
        {
            WorkspaceService service = new WorkspaceService(new JsonFileStore(_directory));
            service.Load();
            return service;
        }
    }
}
