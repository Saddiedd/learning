#include <iostream>
#include <iomanip>
#include <sstream>
#include <cctype>
#include <string>
#include <cstring>
#include <conio.h>

using namespace std;

extern "C" {
    int __cdecl encryption(char* str, const char* key);
    void __cdecl decryption(char* str, const char* key);
    int __cdecl caesarEncrypt(char* str, int shift);
    void __cdecl caesarDecrypt(char* str, int shift);
}
int inputHexBytesToCharArray(char* buffer, int bufferSize) {
    cout << "Enter hex bytes separated by spaces (e.g., 41 42 43 00 FF):" << endl;
    cout << "> ";
    cin.ignore();  // очищаем буфер
    string input;
    getline(cin, input);

    if (input.empty()) {
        cout << "Error: Empty input!" << endl;
        return -1;
    }

    // создание поток ввода
    stringstream ss(input);
    string hexByte;
    int byteCount = 0;

    // Очищаем буфер
    memset(buffer, 0, bufferSize);

    while (ss >> hexByte) {
        // Проверяем, не превышен ли размер буфера
        if (byteCount >= bufferSize) {
            cout << "Error: Buffer overflow! Max " << bufferSize << " bytes allowed." << endl;
            return -1;
        }

        // Проверяем длину hex строки (1-2 символа)
        if (hexByte.length() < 1 || hexByte.length() > 2) {
            cout << "Error: Invalid hex byte '" << hexByte
                << "'. Must be 1-2 hex digits." << endl;
            return -1;
        }

        // Проверяем, что все символы - hex цифры
        bool validHex = true;
        for (char c : hexByte) {
            if (!isxdigit(c)) {
                validHex = false;
                break;
            }
        }

        if (!validHex) {
            cout << "Error: '" << hexByte << "' is not a valid hex value." << endl;
            return -1;
        }

        // Конвертируем hex в десятичное число (байт)
        try {
            // stoi с base=16 конвертирует hex строку в int
            int decimalValue = stoi(hexByte, nullptr, 16);

            // Проверяем, что значение в диапазоне 0-255
            if (decimalValue < 0 || decimalValue > 255) {
                cout << "Error: Value " << hexByte << " (dec " << decimalValue
                    << ") is out of byte range (0-255)." << endl;
                return -1;
            }

            // Записываем в массив char как десятичное значение
            buffer[byteCount] = static_cast<char>(decimalValue);
            byteCount++;

        }
        catch (const exception& e) {
            cout << "Error converting '" << hexByte << "': " << e.what() << endl;
            return -1;
        }
    }

    if (byteCount == 0) {
        cout << "Error: No valid bytes entered!" << endl;
        return -1;
    }
}

void printHex(const char* str, const char* label) {
    cout << label << ": ";

    // Временная копия для безопасного вывода
    char temp[250];
    strncpy_s(temp, sizeof(temp), str, _TRUNCATE);

    for (int i = 0; i < 250 && temp[i] != '\0'; i++) {
        cout << hex << setw(2) << setfill('0')
            << (int)(unsigned char)temp[i] << " ";
    }
    cout << dec << endl;
}

void printDec(const char* str, const char* label) {
    cout << label << ": ";

    // Временная копия для безопасного вывода
    char temp[250];
    strncpy_s(temp, sizeof(temp), str, _TRUNCATE);

    for (int i = 0; i < 250 && temp[i] != '\0'; i++) {
        cout << dec << setw(2) << setfill('0')
            << (int)(unsigned char)temp[i] << " ";
    }
    cout << dec << endl;
}

void printVisible(const char* str, const char* label) {
    cout << label << ": ";

    char temp[250];
    strncpy_s(temp, sizeof(temp), str, _TRUNCATE);

    for (int i = 0; i < 250 && temp[i] != '\0'; i++) {
        if (temp[i] >= 32 && temp[i] <= 126) {
            // Печатный символ
            cout << temp[i];
        }
        else if (temp[i] == 0) {
            // Нулевой символ (конец строки)
            break;
        }
        else {
            // Непечатный символ
            cout << "\\x" << hex << setw(2) << setfill('0')
                << (int)(unsigned char)temp[i] << dec;
        }
    }
    cout << endl;
}

void Caesar(char* text, int shift, bool if_decrypt) {
    cout << "______________________TESTING CAESAR ENCRYPTION______________________" << endl;
    char original[250]; // строка с оригинаом сообщения
    strncpy_s(original, sizeof(original), text, _TRUNCATE); // копируем
    
    // печать оригианала в разных форматах
    printVisible(original, "Original (Raw)");
    printDec(original, "Original (Dec)");       
    printHex(original, "Original (Hex)");
    cout << "Shift: " << shift << endl; // смещение

    if (!if_decrypt) // если шфируем, то зайдём в этот блок
    {
        // вывод шифрованного сообщения в разных форматах
        int processed = caesarEncrypt(text, shift);
        printVisible(text, "After Caesar encrypt (Raw) : ");
        printHex(text, "After Caesar encrypt (Hex)");
        printDec(text, "After Caesar encrypt (Dec)");
    }

    //расшифровка для теста
    caesarDecrypt(text, shift);
    printVisible(text, "After Caesar decrypt : ");  

    if (!if_decrypt)  // есравниваем шифровку и расшифровку
    {
        if (strcmp(original, text) == 0) {
            cout << "SUCCESS" << endl;
        }
        else {
            cout << "ERROR" << endl;
        }
    }
}

void XOR(char* text, char* key, bool if_decrypt) {
    cout << "______________________TESTING XOR ENCRYPTION______________________" << endl;
    char original[50]; //строка с оригинаом 
    strncpy_s(original, sizeof(original), text, _TRUNCATE); // копируем

    // вывод оригинала строки и ключа в разных форматах
    printVisible(original, "Original (Raw)");
    printDec(original, "Original (Dec)");
    printHex(original, "Original (Hex)");
    printVisible(key, "Key");
    printDec(key, "Key (Dec)");
    printHex(key, "Key (Hex)");
    

    

    if (!if_decrypt) // если шифровка - шфируем и выводим
    {
        int processed = encryption(text, key);
        printVisible(text, "After XOR encrypt(Raw) : ");
        printHex(text, "After XOR encrypt (Hex)");
        printDec(text, "After XOR encrypt (Dec)");
    }

    // рашифровка для теста 
    decryption(text, key);
    printVisible(text, "After XOR decrypt: ");

    if (!if_decrypt)
    {
        if (strcmp(original, text) == 0) {
            cout << "SUCCESS" << endl;
        }
        else {
            cout << "ERROR" << endl;
        }
    }
}

void XOR_Caesar(char* text, char* key, int shift, bool if_decrypt)
{
    cout << "______________________ TESTING XOR_CEASAR ENCRYPTION ______________________" << endl;
    char original[50]; // буфер строки с оригиналом
    strncpy_s(original, sizeof(original), text, _TRUNCATE); // копируем

    // вывод оригинала и ключа и сдвига в разных форматах
    printVisible(original, "Original (Raw)");
    printDec(original, "Original (Dec)");
    printHex(original, "Original (Hex)");
    printVisible(key, "Key");
    printDec(key, "Key (Dec)");
    printHex(key, "Key (Hex)");
    cout << "Shift: " << shift << endl;

    if (!if_decrypt) // если шифровка - шифруем сначала одним способом, потом другим 
    {
        int processed = encryption(text, key);
        processed = caesarEncrypt(text, shift);

        printVisible(text, "After encrypt (Raw) : ");
        printHex(text, "After encrypt (Hex)");
        printDec(text, "After encrypt (Dec)");
    }
    
    // расшифровка в обратном порядке для теста
    caesarDecrypt(text, shift);
    decryption(text, key);
    
    printVisible(text, "After decrypt: ");

    if (!if_decrypt)
        { 
        if (strcmp(original, text) == 0) {
            cout << "SUCCESS" << endl;
        }
        else {
            cout << "ERROR" << endl;
        }
    }
}

int main() {
    int choice;

    do {
        cout << "\n______________________ MAIN MENU ______________________" << endl;
        cout << "1. XOR encryption" << endl;
        cout << "2. Caesar cipher" << endl;
        cout << "3. XOR then Caesar" << endl;
        cout << endl;
        cout << "4. decrypt message by XOR" << endl;
        cout << "5. decrypt message by Caesar" << endl;
        cout << "6. decrypt message by XOR then by Caesar" << endl;
        cout << endl;
        cout << "0. Exit" << endl;
        cout << "Choice: ";
        cin >> choice;
        cin.ignore();  // очищаем буфер
        char text[50];
        char key[50];
        int shift;              // параметры для вызова функций
        bool if_decrypt = 0;
        bool if_hex = 0;
        switch (choice) {
        case 1:
            // стартовый ввод
            cout << "Enter string: ";
            cin.getline(text, 50);

            cout << "Enter key: ";
            cin.getline(key, 50);
            XOR(text, key, if_decrypt);
            break;

        case 2:
            
            // стартовый ввод
            cout << "Enter string: ";
            cin.getline(text, 50);

            cout << "Enter shift: ";
            cin >> shift;

            Caesar(text, shift, if_decrypt);
            break;

        case 3:
            // стартовый ввод
            cout << "Enter string: ";
            cin.getline(text, 50);

            cout << "Enter key: ";
            cin.getline(key, 50);

            cout << "Enter shift: ";
            cin >> shift;

            XOR_Caesar(text, key, shift, if_decrypt);
        
        case 4:
            // стартовый ввод
            // тут расшифровка, поэтому раздел кода с шифровкой выполняться не будет
            if_decrypt = 1;
            
            cout << "Write message in hex bytes? (0/1 - no/yes): ";
            cin >> if_hex;

            if (!if_hex)
            {
                cin.ignore();
                cout << "Enter message: ";
                cin.getline(text, 50);
            }

            else
            {
                inputHexBytesToCharArray(text, 50); // ввод байт строки
            }

            cout << "Enter key: ";
            cin.getline(key, 50);

            XOR(text, key, if_decrypt);
            break;

        case 5:
            if_decrypt = 1;
            cout << "Write message in hex bytes? (0/1 - no/yes): ";
            cin >> if_hex;

            if (!if_hex)
            {
                cin.ignore();
                cout << "Enter message: ";
                cin.getline(text, 50);
            }

            else
            {
                inputHexBytesToCharArray(text, 50);// ввод байт строки
            }

            cout << "Enter shift: ";
            cin >> shift;

            Caesar(text, shift, if_decrypt);

            break;

        case 6:
            if_decrypt = 1;
            cout << "Write message in hex bytes? (0/1 - no/yes): ";
            cin >> if_hex;

            if (!if_hex)
            {
                cin.ignore();
                cout << "Enter message: ";
                cin.getline(text, 50);
            }

            else
            {
                inputHexBytesToCharArray(text, 50);// ввод байт строки
            }

            cout << "Enter key: ";
            cin.getline(key, 50);

            cout << "Enter shift: ";
            cin >> shift;

            XOR_Caesar(text, key, shift, if_decrypt);
            break;

        case 0:
            cout << "Exiting" << endl;
            break;

        default:
            cout << "Invalid choice!" << endl;
        }

        if (choice != 0) {
            cout << "\nPress any key to continue...";
            _getch();
        }

    } while (choice != 0);

    return 0;
}