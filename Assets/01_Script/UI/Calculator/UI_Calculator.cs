using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum Operation
{
    Add,
    Subtract,
    Multiply,
    Divide
}

public class UI_Calculator : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _text;
    [SerializeField] private Button[] _numberButtons;
    [SerializeField] private Button[] _operatorButtons;
    [SerializeField] private Button _calculateButton;
    [SerializeField] private CalcRequestPractice _calcRequestPractice;

    private int _number1 = 0;
    private int _number2 = 0;

    private string _operation = "";

    private int _cursor = 0;
    private bool _isNumber1Entered = false;

    private void Start()
    {
        _calculateButton.onClick.AddListener(OnCalculateButtonClick);
        for (int i = 0; i < _numberButtons.Length; i++)
        {
            int number = i;
            _numberButtons[number].onClick.AddListener(() => NumberButtonOnClick(number));
        }

        for (int j = 0; j < _operatorButtons.Length; j++)
        {
            int operation = j;
            _operatorButtons[operation].onClick.AddListener(() => OperatorButtonOnClick((Operation)operation));
        }
    }

    private void NumberButtonOnClick(int number)
    {
        _text.text += $"{number}";
    }

    private void OperatorButtonOnClick(Operation operation)
    {
        if (!_isNumber1Entered)
        {
            _number1 = int.Parse(_text.text[_cursor..]);
        }
        else
        {
            throw new InvalidOperationException("Operator can be entered only one time");
        }

        _isNumber1Entered = true;

        switch (operation)
        {
            case Operation.Add:
                _text.text += "+";
                _operation = "add";
                break;
            case Operation.Subtract:
                _text.text += "-";
                _operation = "sub";
                break;
            case Operation.Multiply:
                _text.text += "*";
                _operation = "mul";
                break;
            case Operation.Divide:
                _text.text += "/";
                _operation = "div";
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(operation), operation, null);
        }

        _cursor = _text.text.Length;
    }

    private void OnCalculateButtonClick()
    {
        _isNumber1Entered = false;
        _number2 = int.Parse(_text.text[_cursor..]);

        StartCoroutine(_calcRequestPractice.Calculate(_number1, _number2, _operation,
            result => { _text.text += $"={result}"; }));
    }
}
