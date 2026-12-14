using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using GameAtlas.Features.Workspace;
using GameAtlas.Infrastructure.Igdb;
using GameAtlas.Models;
using UnityEngine.UIElements;

namespace GameAtlas.Presentation
{
    // Workspace 화면. 프로젝트·컬렉션 목록과 저장된 레퍼런스(메모·태그 포함)를 다룬다
    public sealed class WorkspacePresenter : IDisposable
    {
        private readonly GameAtlasUI _ui;
        private readonly WorkspaceService _workspace;
        private readonly TextField _projectName;
        private readonly TextField _collectionName;
        private readonly VisualElement _collectionCreateRow;
        private readonly ScrollView _projects;
        private readonly ScrollView _collections;
        private readonly ScrollView _references;
        private readonly Label _collectionsCaption;
        private readonly Label _refTitle;
        private readonly Label _refCount;
        private readonly UiState _state;

        private string _selectedCollectionId;
        private string _pendingDeleteId;
        private CancellationTokenSource _imagesCts = new CancellationTokenSource();
        private bool _visible;

        public WorkspacePresenter(VisualElement root, GameAtlasUI ui)
        {
            _ui = ui;
            _workspace = ui.Services.Workspace;

            // 요소를 찾는다
            _projectName = root.Q<TextField>("ws-project-name");
            _collectionName = root.Q<TextField>("ws-collection-name");
            _collectionCreateRow = root.Q("ws-collection-create-row");
            _projects = root.Q<ScrollView>("ws-projects");
            _collections = root.Q<ScrollView>("ws-collections");
            _references = root.Q<ScrollView>("ws-references");
            _collectionsCaption = root.Q<Label>("ws-collections-caption");
            _refTitle = root.Q<Label>("ws-ref-title");
            _refCount = root.Q<Label>("ws-ref-count");
            _state = new UiState(root, "ws");

            // 생성 버튼을 연결한다
            _projectName.textEdition.placeholder = "새 프로젝트 이름";
            _collectionName.textEdition.placeholder = "새 컬렉션 이름";
            root.Q<Button>("ws-project-create").clicked += CreateProject;
            root.Q<Button>("ws-collection-create").clicked += CreateCollection;
            _workspace.Changed += OnChanged;
        }

        public string SelectedProjectId { get; private set; }

        // 화면을 열고 프로젝트를 고른다
        public void Show(string projectId)
        {
            _visible = true;
            if (!string.IsNullOrEmpty(projectId))
            {
                SelectProject(projectId);
                return;
            }

            Render();
        }

        public void Dispose()
        {
            _workspace.Changed -= OnChanged;
            _imagesCts.Cancel();
        }

        private void OnChanged()
        {
            if (_visible)
            {
                Render();
            }
        }

        private void SelectProject(string projectId)
        {
            SelectedProjectId = projectId;
            _selectedCollectionId = null;
            _pendingDeleteId = null;
            Render();
        }

        // 세 열을 모두 다시 그린다
        private void Render()
        {
            // 선택이 사라졌으면 첫 항목으로 바꾼다
            Project project = _workspace.FindProject(SelectedProjectId) ?? _workspace.Projects.FirstOrDefault();
            SelectedProjectId = project?.Id;
            Collection collection = project?.Collections.FirstOrDefault(c => c.Id == _selectedCollectionId) ?? project?.Collections.FirstOrDefault();
            _selectedCollectionId = collection?.Id;

            RenderProjects();
            RenderCollections(project);
            RenderReferences(project, collection);
        }

        // 프로젝트 목록을 그린다
        private void RenderProjects()
        {
            _projects.Clear();
            foreach (Project project in _workspace.Projects)
            {
                string id = project.Id;
                int count = project.Collections.Sum(c => c.References.Count);
                _projects.Add(CreateListItem(project.Name, count.ToString(), id == SelectedProjectId, id,
                    () => SelectProject(id), () => _workspace.DeleteProject(id)));
            }
        }

        // 고른 프로젝트의 컬렉션 목록을 그린다
        private void RenderCollections(Project project)
        {
            _collections.Clear();
            _collectionCreateRow.SetEnabled(project != null);
            _collectionsCaption.text = project == null ? "컬렉션" : $"컬렉션 · {project.Name}";
            if (project == null)
            {
                return;
            }

            foreach (Collection collection in project.Collections)
            {
                string id = collection.Id;
                string projectId = project.Id;
                _collections.Add(CreateListItem(collection.Name, collection.References.Count.ToString(), id == _selectedCollectionId, id,
                    () =>
                    {
                        _selectedCollectionId = id;
                        _pendingDeleteId = null;
                        Render();
                    },
                    () => _workspace.DeleteCollection(projectId, id)));
            }
        }

        // 고른 컬렉션의 레퍼런스를 그린다
        private void RenderReferences(Project project, Collection collection)
        {
            // 이전 이미지 로딩을 취소한다
            _imagesCts.Cancel();
            _imagesCts = new CancellationTokenSource();
            _references.Clear();

            // 빈 상태를 먼저 처리한다
            if (project == null)
            {
                _refTitle.text = "레퍼런스";
                _refCount.text = "";
                _state.Empty("프로젝트가 없습니다", "왼쪽에서 프로젝트를 만들면 기본 컬렉션이 함께 생깁니다. 그다음 Explore나 Archive에서 게임과 이미지를 저장하세요.");
                return;
            }

            if (collection == null)
            {
                _refTitle.text = project.Name;
                _refCount.text = "";
                _state.Empty("컬렉션이 없습니다", "가운데 열에서 컬렉션을 만드세요.");
                return;
            }

            _refTitle.text = $"{project.Name} / {collection.Name}";
            _refCount.text = $"레퍼런스 {collection.References.Count}개";
            if (collection.References.Count == 0)
            {
                _state.Empty("빈 컬렉션입니다", "게임 상세의 \"게임 레퍼런스 저장\"이나 이미지의 \"저장\" 버튼으로 레퍼런스를 모으세요.");
                return;
            }

            _state.Hide();
            foreach (Reference reference in collection.References)
            {
                _references.Add(CreateReferenceItem(project.Id, collection.Id, reference));
            }
        }

        // 레퍼런스 카드 하나를 만든다
        private VisualElement CreateReferenceItem(string projectId, string collectionId, Reference reference)
        {
            // 종류·이름·출처·생성일을 채운다
            VisualElement item = _ui.Templates.ReferenceItem();
            bool isGame = reference.Type == ReferenceType.Game;
            Label badge = item.Q<Label>("badge");
            badge.text = isGame ? "게임" : ImageTileFactory.KindLabel(reference.ImageKind ?? MediaKind.Screenshot);
            badge.AddToClassList(isGame ? "game" : reference.ImageKind == MediaKind.Artwork ? "artwork" : "screenshot");
            item.Q<Label>("title").text = reference.GameName;
            string mock = reference.IsMock ? " · MOCK 데이터" : "";
            item.Q<Label>("meta").text = $"IGDB 게임 ID {reference.GameId} · {reference.CreatedAt.ToLocalTime():yyyy-MM-dd HH:mm} 저장{mock}";

            // 썸네일을 채운다
            VisualElement thumb = item.Q("thumb");
            thumb.EnableInClassList("game", isGame);
            string size = isGame ? IgdbImage.CoverBig : IgdbImage.ScreenshotMed;
            UiImage.Bind(thumb, _ui.Services.Images, reference.ImageId, size, _imagesCts.Token);

            // 메모와 태그를 채우고 저장을 연결한다
            TextField memo = item.Q<TextField>("memo");
            TextField tags = item.Q<TextField>("tags");
            memo.SetValueWithoutNotify(reference.Memo ?? "");
            tags.SetValueWithoutNotify(string.Join(", ", reference.Tags ?? new List<string>()));
            string referenceId = reference.Id;
            item.Q<Button>("save-notes").clicked += () =>
            {
                _workspace.UpdateReferenceNotes(projectId, collectionId, referenceId, memo.value, WorkspaceService.ParseTags(tags.value));
                _ui.ShowToast("메모와 태그를 저장했습니다");
            };

            // 열기와 삭제를 연결한다
            item.Q<Button>("open").clicked += () => Open(reference);
            Button delete = item.Q<Button>("delete");
            SetupConfirmDelete(delete, referenceId, () => _workspace.DeleteReference(projectId, collectionId, referenceId));
            return item;
        }

        // 게임은 상세로, 이미지는 확대 보기로 연다
        private void Open(Reference reference)
        {
            if (reference.Type == ReferenceType.Game || reference.ImageKind == null || reference.ImageKind == MediaKind.Cover)
            {
                _ui.OpenDetail(reference.GameId);
                return;
            }

            MediaAsset asset = new MediaAsset
            {
                Kind = reference.ImageKind.Value,
                ImageId = reference.ImageId,
                GameId = reference.GameId,
                GameName = reference.GameName
            };
            _ui.Viewer.Open(new List<MediaAsset> { asset }, 0, reference.SourceUrl);
        }

        // 목록 한 줄(프로젝트·컬렉션)을 만든다
        private VisualElement CreateListItem(string name, string count, bool selected, string id, Action select, Action delete)
        {
            VisualElement item = _ui.Templates.ListItem();
            item.Q<Label>("name").text = name;
            item.Q<Label>("count").text = count;
            item.EnableInClassList("selected", selected);
            item.RegisterCallback<ClickEvent>(_ => select());
            Button deleteButton = item.Q<Button>("delete");
            deleteButton.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
            SetupConfirmDelete(deleteButton, id, delete);
            return item;
        }

        // 삭제 버튼은 두 번 눌러야 지운다
        private void SetupConfirmDelete(Button button, string id, Action delete)
        {
            if (_pendingDeleteId == id)
            {
                button.text = "삭제 확인";
                button.style.display = DisplayStyle.Flex;
            }

            button.clicked += () =>
            {
                if (_pendingDeleteId != id)
                {
                    // 첫 번째 누름은 확인 상태로만 바꾼다
                    _pendingDeleteId = id;
                    button.text = "삭제 확인";
                    button.style.display = DisplayStyle.Flex;
                    return;
                }

                _pendingDeleteId = null;
                delete();
                _ui.ShowToast("삭제했습니다");
            };
        }

        private void CreateProject()
        {
            Project project = _workspace.CreateProject(_projectName.value);
            _projectName.value = "";
            SelectProject(project.Id);
            _ui.ShowToast($"프로젝트 \"{project.Name}\"를 만들었습니다 (기본 컬렉션 포함)");
        }

        private void CreateCollection()
        {
            if (SelectedProjectId == null)
            {
                return;
            }

            Collection collection = _workspace.CreateCollection(SelectedProjectId, _collectionName.value);
            _collectionName.value = "";
            if (collection != null)
            {
                _selectedCollectionId = collection.Id;
                Render();
            }
        }
    }
}
