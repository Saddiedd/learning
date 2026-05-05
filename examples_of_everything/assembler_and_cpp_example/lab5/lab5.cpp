#include <iostream>
#include <cstring>
#include <conio.h>

using namespace std;

// Объявления ассемблерных функций (stdcall)
extern "C" {
    int __stdcall search_first(char* str1, char* str2, int len1, int len2);
    int __stdcall search_last(char* str1, char* str2, int len1, int len2);
}

int main() {
    char main_str[250];
    char sub_str[250];
    int first_pos, last_pos;

    // ВВОД ДАННЫХ
    cout << "Enter main string: ";
    cin.getline(main_str, 250);

    cout << "Enter substring: ";
    cin.getline(sub_str, 250);

    // Вычисление длин строк 
    int len1 = strlen(main_str);
    int len2 = strlen(sub_str);


    // ВЫЗОВ АССЕМБЛЕРНЫХ ФУНКЦИЙ
    // stdcall - функция сама очищает стек
    first_pos = search_first(main_str, sub_str, len1, len2);
    last_pos = search_last(main_str, sub_str, len1, len2);

    // ВЫВОД 
    if (first_pos == -1) {
        cout << "Substring not found" << endl;
    }
    else {
        cout << "First at position: " << first_pos << endl;
        cout << "Last at position: " << last_pos << endl;
    }
    _getch();
    return 0;
}

