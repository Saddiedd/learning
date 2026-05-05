from reedsolo import RSCodec

class RSECC:
    """
    Reed-Solomon over bytes. Good for demo robustness.
    nsym: number of parity bytes added. Bigger => stronger, less capacity.
    """
    def __init__(self, nsym: int = 64):
        if nsym <= 0:
            raise ValueError("nsym must be > 0")
        self.nsym = nsym
        self.rsc = RSCodec(nsym)

    def encode(self, msg: bytes) -> bytes:
        return bytes(self.rsc.encode(msg))

    def decode(self, codeword: bytes) -> bytes:
        # returns original message (parity stripped)
        decoded = self.rsc.decode(codeword)
        # reedsolo returns tuple sometimes depending on version
        if isinstance(decoded, tuple):
            return bytes(decoded[0])
        return bytes(decoded)
