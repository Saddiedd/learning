include 'include\win32a.inc'

format MS COFF

extrn '_strlen' as strlen  ; внешняя функция из C/C++


public caesarEncrypt as '_caesarEncrypt'
public caesarDecrypt as '_caesarDecrypt'


section '.code' code readable executable


caesarEncrypt:
    push ebp             ; пролог функции шифрования, сохраняем базу
    mov  ebp, esp
    push esi             ; сохраняем все регистры перед работой функции
    push ebx             ; чтобы они остались неизменными после работы
    push ecx
    push edx                                               ; ESI - исходная строка
    mov  esi, [ebp+8]    ; string                          ; EBX - смещение
    mov  ebx, [ebp+12]   ; shift (смещение)                ; ECX - длина строки
                                                           ; EAX - индекс строки
    ; проверяем указатель на строку
    test esi, esi
    jz   .caesar_enc_end    ; если нулевой, конец
    
    ; запись длины строки
    push esi           ; srtlen берет строку из стека
    ccall strlen       ; вызов strlen
    add  esp, 4        ; удаляем esi из стека
    mov  ecx, eax        ; длина строки в ecx
    test ecx, ecx        ; если нулевая - не обрабатываем
    jz   .caesar_enc_end
    
    xor  eax, eax        ; обнулим eax, т.к. там хранится индекс строки (сначала он равен 0)

    ; нормализуем смещение, оно будет не больше 128.
    mov  eax, ebx        ; запишем в eax смещение
    cdq                  ; расширим знаково до edx:eax, чтобы остаток записался в edx
    mov  ebx, 128        ; запишем 128 как делитель в ebx (ASCII (0-127))
    idiv ebx             ; деление на 128. Остаток запишется в edx
    mov  ebx, edx        ; нормализованное смещение помещаем обратно в ebx
    
    ; смещение может быть отрицательным. Нужно просто прибавить 128, если нормализованное отрицательно
    test ebx, ebx
    jns  .positive_shift   ; если смещение всё же положительно, то просто обнулим eax
    add  ebx, 128          ; если нет, то нормализуем прибавлением числа 128 и потом обнулим
    
.positive_shift:
    xor  eax, eax        ; обнуление (т.к. индекс)
    
.caesar_enc_loop:
    ; цикл шифровки
    cmp  eax, ecx        ; в самом начале проверим, достигли ли конца строки
    jge  .caesar_enc_end  ; если да, то конец
    
    mov  dl, [esi+eax]   ; символ строки (байт) запишем в dl, edx до этого не использовался
    
    ; если в строке числовой ноль, то не будем его обрабатывать
    test dl, dl
    jz   .skip_null_enc

    add  dl, bl          ; смещение. Т.к. оно не больше 128, то помещается в bl

    cmp  dl, 127         ; если не вышли за границы, то продолжаем работу
    jle  .char_ok_enc    ; иначе закольцуем и только потом продолжим работу
    sub  dl, 128         ; заколцьовывание смещения.
    
.char_ok_enc:
    ; если после смещения мы не получили ноль, тогда сохраняем в исходну строку (шифруем)
    test dl, dl
    jnz  .store_char_enc
    ; иначе запишем туда тильду, чтобы это не вызвало проблем. При расшифровке это надо учесть
    mov  dl, 126         ; 126 - знак тильды
    
.store_char_enc:
    mov  [esi+eax], dl   ; если проблем не было, просто шифруем символ
    
.skip_null_enc:
    ; переходим к следуещему символу,
    inc  eax              ; меняем индекс
    jmp  .caesar_enc_loop     ; в начало цикла шифровки

.caesar_enc_end:
    pop  edx           ; возвращаем записанные в стек регистры, чтобы оставить их без
    pop  ecx           ; изменения
    pop  ebx
    pop  esi
    mov  esp, ebp
    pop  ebp
    ret


caesarDecrypt:
    ; шифрование аналогично расшифровке. Здесь иначе обрабатывается ситуация с нулём
    push ebp
    mov  ebp, esp
    push esi              ; аналогичная запись в стек
    push ebx
    push ecx
    push edx
    mov  esi, [ebp+8]    ; string
    mov  ebx, [ebp+12]   ; shift
    
    ; проверка нулевого указателя
    test esi, esi
    jz   .caesar_decr_end    ; если ноль - завершение
    
    ; подсчёт длины строки
    push esi             ; ESI - строка
    ccall strlen         ; считает длину
    add  esp, 4          ; удаляем ESI из стека
    mov  ecx, eax        ; длина строки в ecx
    test ecx, ecx        ; если ECX - 0, не шифруем
    jz   .caesar_decr_end
    
    xor  eax, eax        ; обнуляем eax
    
    ; нормализуем смещение, оно будет не больше 128
    mov  eax, ebx        ; eax будет делимыс - смещение
    cdq                  ; расширяем со знаком до edx:eax, чтобы записать в edx остаток
    mov  ebx, 128        ; запишем 128 как делитель в ebx, смещение не будет больше 128 (ASCII (0-127))
    idiv ebx             ; делим на 128.нормализованное смещение в edx
    mov  ebx, edx        ; нормализованное смещение помещаем обратно в ebx

    neg  ebx            ; так как идёт расшифровка, меняем знак смещения
    
    ; проверяем смещение на знак
    test ebx, ebx
    jns  .positive_shift_decr   ; если не отрицательное, просто идём дальше
    add  ebx, 128               ; если отрицательное - закольцовываем, прибавим 128
    
.positive_shift_decr:
    xor  eax, eax        ; обнулим eax, т.к. индекс
    
.caesar_decr_loop:
    ; начало цикла дешифровки
    cmp  eax, ecx        ; сразу проверка на конец строки
    jge  .caesar_decr_end
    
    mov  dl, [esi+eax]   ; сохраняем символ исходной строки
    
     ; если в строке числовой ноль, то не будем его обрабатывать
    test dl, dl
    jz   .skip_null_decr
    
    ; проверка на тильду
    cmp  dl, 126         ; если это не тильда, идём дальше
    jne  .not_tilde_decr
    mov  dl, 0           ; если тильда, то запишем вместо неё ноль
    jmp  .decrypt_char_decr  ; продолжаем расшифровку
    
.not_tilde_decr:
    ; если была не тильда
    add  dl, bl          ; производим смещение
    
    ; проверка выхода за границы
    test dl, dl          ; если после смещения получилось положительное число, кольцевать не надо
    jns  .char_ok_decr
    add  dl, 128         ; закольцовываем в обратном случае
    
.char_ok_decr:
    
.decrypt_char_decr:
    mov  [esi+eax], dl   ; шифровка символа
    
.skip_null_decr:
    ; переход к следующему символу
    inc  eax             ; изменяем индексы
    jmp  .caesar_decr_loop

.caesar_decr_end:
    pop  edx             ; возвращаем записанные в стек регистры, чтобы оставить их без
    pop  ecx             ; изменения
    pop  ebx
    pop  esi
    mov  esp, ebp
    pop  ebp
    ret