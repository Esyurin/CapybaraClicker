using System;
using Cysharp.Threading.Tasks;

namespace GameAtlas.Infrastructure
{
    // 진행 중인 UniTask 하나를 여러 호출자가 동시에 기다릴 수 있게 감싸는 도우미
    public static class SharedTask
    {
        // 작업 결과를 UniTaskCompletionSource로 옮겨 여러 번 await할 수 있게 한다
        public static UniTask<T> Share<T>(UniTask<T> task)
        {
            UniTaskCompletionSource<T> source = new UniTaskCompletionSource<T>();
            Forward(task, source).Forget();
            return source.Task;
        }

        // 결과·취소·예외를 그대로 넘긴다
        private static async UniTaskVoid Forward<T>(UniTask<T> task, UniTaskCompletionSource<T> source)
        {
            try
            {
                source.TrySetResult(await task);
            }
            catch (OperationCanceledException exception)
            {
                source.TrySetCanceled(exception.CancellationToken);
            }
            catch (Exception exception)
            {
                source.TrySetException(exception);
            }
        }
    }
}
