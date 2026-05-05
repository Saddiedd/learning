include 'include\win32a.inc'

format MS COFF

extrn '_strlen' as strlen  ; внешняя функция из C/C++

public encryption as '_encryption'
public decryption as '_decryption'

section '.code' code readable executable

encryption:
    push ebp
    mov  ebp, esp      ; пролог функции шифрования, сохраняем базу         ; ECX - длина строки
    push esi                                                               ; EDX - длина ключа
    push edi           ; сохраняем все регистры перед работой функции      ; EAX - индекс строки
    push ebx           ; чтобы они остались неизменными после работы       ; EBX - индекс ключа
    push ecx                                                               ; ESI - исходна строка
    push edx                                                               ; EDi - ключ
    mov  esi, [ebp+8]    ; сохраняем переданные параметры - string
    mov  edi, [ebp+12]   ;                                -  key
    
    ; Проверяем указатели
    test esi, esi         ; если указатель строки нулевой, то не обрабатываем
    jz   .xor_enc_end
    test edi, edi         ; если указатель ключа нулевой, то тоже не обрабатываем
    jz   .xor_enc_end
    
    ; Получаем длину строки
    push esi              ; strlen берёт аргумент из стека
    ccall strlen          ; вызов функции подсчёта длины
    add  esp, 4           ; удаляем esi из стека, ccall не делает этого автоматически
    mov  ecx, eax         ; длина строки помещается в ecx

    test ecx, ecx         ; если длина нулевая, обработка не производится
    jz   .xor_enc_end

    ; Получаем длину ключа
    push ecx             ; ccall strlen задействует также и ECX, сохраним его
    push edi             ; считаем длину из edi, поэтому также сохраняем в стек
    ccall strlen         ; вызов
    add  esp, 4          ; удаляем edi
    pop ecx              ; возвращаем ecx
    mov  edx, eax        ; длина ключа в edx

    test edx, edx        ; если длина нулевая, обработка не производится
    jz   .xor_enc_end
    
    xor  eax, eax        ; индекс в строке (счетчик)
    xor  ebx, ebx        ; индекс в ключе

.xor_enc_loop:
    ; цикл шифрования
    cmp  ebx, edx               ; Проверяем не достигли ли конца ключа, сравниваем длину и индекс
    jge   .if_end_of_string     ; если после инкремента индексов
                                ; дошли до конца ключа, надо посмотреть, не обработали ли всю строку
    cmp  eax, ecx               ; также снова проверим, обработали ли строку
    jge  .xor_enc_end           ; если да - конец

    push edx                    ; в EDX длина ключа. Мы задействуем dh и dl, поэтому сначала сохраним
    xor edx, edx                ; очистим EDX, так как дальше работа идёт с dh и dl
    ; Получаем символ строки и ключа
    mov  dh, [esi+eax]   ; символ строки
    mov  dl, [edi+ebx]   ; символ ключа
    
    ; XOR шифрование
    xor  dh, dl
    test dh, dh                 ; 0 - конец строки. Если в результате xor получился числовой ноль,
    jz .zero_after_xor_enc      ; надо заменить его на строковый, чтобы это не было концом строки


.xor_continue_after_xor_enc:    ; после обработки числового нуля продолжаем цикл
    mov  [esi+eax], dh          ; сохраняем результат шифрования в исходную строку...
    pop edx                     ; исходная строка изменяется - происходит шифровка
    inc  eax                    ; возвращаем edx, которое раннее было записано в стек
    inc  ebx                    ; изменяем индексы
    jmp  .xor_enc_loop          ; цикл продолжается, все проверки в начале


.if_end_of_string:
    ; Дополнительная проверка на конец строки в случае, когда достигли конца ключа
    cmp  eax, ecx              ; проверяем, дошли ли до конца
    jge  .xor_enc_end          ; если да - конец
    xor ebx, ebx               ; если нет, сбросим индекс ключа
    jmp .xor_enc_loop          ; и продолжим шифрование. Так получается циклический ключ.
                               ; даже если длина ключа меньше длины строки - шифровка будет успешной

.zero_after_xor_enc:            ; обработка ситуации, когда получили 0 после xor
    add dh, 48                  ; 48 - это символ нуля, прибавляем к 0 число 48
    jmp .xor_continue_after_xor_enc  ; получили ASCII код нуля, продолжаем шифрование

.xor_enc_end:
    mov eax, ebx      ; debug
    pop  edx
    pop  ecx          ; возвращаем записанные в стек регистры, чтобы оставить их без
    pop  ebx          ; изменения
    pop  edi
    pop  esi
    mov  esp, ebp
    pop  ebp
    ret



decryption:
    ; шифрование аналогично расшифровке. Здесь иначе обрабатывается ситуация с нулём
    push ebp
    mov  ebp, esp
    push esi              ; аналогичная запись в стек
    push edi
    push ebx
    push ecx
    push edx
    mov  esi, [ebp+8]    ; string
    mov  edi, [ebp+12]   ; key
    
    ; Проверяем указатели
    test esi, esi
    jz   .xor_decr_end    ; нулевые ли указатели?
    test edi, edi
    jz   .xor_decr_end
    
    ; Получаем длину строки
    push esi
    ccall strlen
    add  esp, 4
    mov  ecx, eax        ; длина строки в ecx

    test ecx, ecx
    jz   .xor_decr_end     ; нулевая ли длина?

    ; Получаем длину ключа
    push ecx
    push edi             ; strlen задействует ECX, сохраним перед вызовом
    ccall strlen
    add  esp, 4
    pop ecx
    mov  edx, eax        ; длина ключа в edx

    test edx, edx
    jz   .xor_decr_end    ; нулевая ли длина?
    
    xor  eax, eax        ; индекс в строке (счетчик)
    xor  ebx, ebx        ; индекс в ключе

.xor_decr_loop:
    ; цикл расшифровки
    cmp  ebx, edx                ; Проверяем не достигли ли конца ключа сравниваем длину и индекс
    jge   .if_end_of_string      ; нужно проверить, достигли ли конца строки тоже

    cmp  eax, ecx                ; также снова проверяем на конец строки
    jge  .xor_decr_end
    push edx                     ; сохраним edx, т.к. дальше работаем с ним
    xor edx, edx

    ; Получаем символ строки и ключа
    mov  dh, [esi+eax]   ; символ строки
    mov  dl, [edi+ebx]   ; символ ключа

    ; обработка нуля
    cmp dh, 48   ; если получили символ 0 (ASCII), нужно записать числовой ноль вместо него для XOR
    je .zero_after_xor_decr

.xor_continue_after_xor_decr:
    ; продолжение цикла после обработки нуля
    xor  dh, dl          ; расшифровка
    mov  [esi+eax], dh   ; сохраняем результат
    pop edx              ; вытаскиваем edx
    inc  eax             ; меняем индексы
    inc  ebx

    jmp  .xor_decr_loop   ; переход в начало цикла


.if_end_of_string:
    ; блок проверки на конец строки, если достигли конца ключа
    cmp  eax, ecx           ; конец строки?
    jge  .xor_decr_end      ; конец
    xor ebx, ebx            ; иначе обнулим индекс ключа
    jmp .xor_decr_loop      ; продолжим расшифровку

.zero_after_xor_decr:
    ; обработка нуля
    sub dh, 48      ;если ASCII ноль, тогда вычтем 48, чтобы получить числовой ноль
    jmp .xor_continue_after_xor_decr      ; продолжим расшифровку


.xor_decr_end:
    mov eax, ebx       ; debug
    pop  edx
    pop  ecx
    pop  ebx            ; возвращаем записанные в стек регистры
    pop  edi
    pop  esi
    mov  esp, ebp
    pop  ebp
    ret
