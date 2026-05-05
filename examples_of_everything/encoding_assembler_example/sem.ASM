include 'include\win32a.inc'

format MS COFF

extrn '_strlen' as strlen  ; внешняя функция из C/C++

public encryption as '_encryption'
public decryption as '_decryption'

section '.code' code readable executable

encryption:
       push ebp
       mov  ebp, esp
       
       push esi
       push edi
       push ebx
       
       mov  esi, [ebp+8]    ; string
       mov  edi, [ebp+12]   ; key
       
       push esi
       call strlen
       add  esp, 4
       mov  ebx, eax        ; длина строки в ebx
       
       push edi
       call strlen
       add  esp, 4
       mov  edx, eax        ; длина ключа в edx
       
       test edx, edx
       jz   .end
       
       xor  ecx, ecx        ; индекс в строке
       xor  eax, eax        ; индекс в ключе
       
.encrypt_loop:
       push edx
       xor edx, edx

       cmp  ecx, ebx
       jge  .end
       
       mov  dh, [esi+ecx]   ; символ строки
       mov  dl, [edi+eax]   ; символ ключа
       
       xor  dh, dl          ; XOR шифрование
       mov  [esi+ecx], dh   ; сохраняем результат

       pop edx

       inc  ecx
       inc  eax


       cmp  eax, edx
       jb   .encrypt_loop
       
       xor  eax, eax
       jmp  .encrypt_loop
       
.end:
       pop  ebx
       pop  edi
       pop  esi
       mov  esp, ebp
       pop  ebp
       ret

decryption:
    jmp encryption  ; Для XOR шифрования расшифровка = шифрование