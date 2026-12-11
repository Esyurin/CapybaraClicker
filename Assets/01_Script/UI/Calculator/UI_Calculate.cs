using System;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class UI_Calculate : MonoBehaviour
{
    private const string Add = "add";
    private const string Sub = "sub";
    private const string Mul = "mul";
    private const string Div = "div";

    [SerializeField] private TMP_InputField _number1;
    [SerializeField] private TMP_InputField _number2;

    [SerializeField] private Button _addButton;
    [SerializeField] private Button _subButton;
    [SerializeField] private Button _mulButton;
    [SerializeField] private Button _divButton;

    [SerializeField] private TextMeshProUGUI _result;

    [SerializeField] private CalcRequestPractice _practice;

    private void Start()
    {
        _addButton.onClick.AddListener(() => _ = Calculate(Add));
        _subButton.onClick.AddListener(() => _ = Calculate(Sub));
        _mulButton.onClick.AddListener(() => _ = Calculate(Mul));
        _divButton.onClick.AddListener(() => _ = Calculate(Div));
    }

    private void OnDestroy()
    {
        _addButton.onClick.RemoveAllListeners();
        _subButton.onClick.RemoveAllListeners();
        _mulButton.onClick.RemoveAllListeners();
        _divButton.onClick.RemoveAllListeners();
    }

    private async UniTask Calculate(string operation)
    {
        if (!int.TryParse(_number1.text, out int number1))
            return;

        if (!int.TryParse(_number2.text, out int number2))
            return;

        string result = await _practice.GetCalculateAsync(number1, number2, operation);
        if (result == null)
        {
            _result.text = "계산하지 못했습니다";
            return;
        }

        _result.text = result;
    }
}
